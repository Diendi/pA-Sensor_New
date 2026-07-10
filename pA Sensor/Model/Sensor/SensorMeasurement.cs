using pA_Sensor.Presenter.ConfigurationUtils;
using System;
using System.Buffers;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace pA_Sensor.Model.Sensor
{
    /// <summary>
    /// Represents the live measurement state for a sensor, including processed current and voltage values,
    /// continuous time tracking, and offset management. Thread-safe for use with event-based data updates.
    /// </summary>
    public class SensorMeasurement : IDisposable
    {
        private string sensorName; // Sensor name for identification
        // Configuration associated with this sensor
        private readonly SensorConfiguration config;

        // Time variables
        private double updateIntervalInSeconds = 0.1; // Time interval for update events
        private const double maxBufferTimeInSeconds = 60.00; // Maximum live raw sample history kept in memory.
        private const double maxPlotTimeLimitInSeconds = 60.00;
        private const int MaxPlotPointsPerUpdate = 20000; // Keep UI preparation bounded at high sampling rates.
        private const int MaxLogSamplesPerUpdate = 200000; // Prevent a delayed update from allocating huge catch-up arrays.
        private double maxPlotTimeInSeconds = maxPlotTimeLimitInSeconds; // Maximum time displayed in the plots.
        private double averagingTimeInSeconds = 5.0; // Time interval for averaging samples
        private double Ts; // Sampling time in seconds

        private int numberOfSamplesForUpdate; // Number of samples to average for update events
        private int sampleCount = 0; // Counter for the number of samples processed since the last update
        private int validCount = 0; // Number of valid samples in the buffer

        // Add new member variables for safety factor and minimum update time
        private double safetyFactor = 2.0;
        private double minimumUpdateTime = 0.1;

        public event EventHandler<MeasurementEventArgs> OnMeasurementUpdated;
        public event EventHandler<RemoteConfigurationChangedEventArgs> OnRemoteConfigurationChanged;
        public event EventHandler<UserInputDTO> OnSensorConfigurationChanged;

        // Lock object to ensure thread safety when updating measurements or toggling offsets
        private readonly object lockObj = new object();

        // Time tracking
        private double time; // Current time in seconds

        // Stopwatch for total measurement time
        private readonly Stopwatch measurementStopwatch = new Stopwatch();
        private bool sensorTimeReferenceInitialized = false;
        private ulong sensorCounterReference = 0;
        private double sensorCounterUnitsPerSample = 1.0;
        private ulong? previousSensorFrameCounterStart = null;
        private int previousSensorFrameSampleCount = 0;
        private double pcTimeReferenceSeconds = 0.0;

        // Averaging helpers for calculating running mean (for offset calculation)
        private readonly MovingAverageCalculator voltageAverage = new MovingAverageCalculator();
        private readonly MovingAverageCalculator currentAverage = new MovingAverageCalculator();

        private int bufferSize;
        private int writeIndex;

        // Publicly accessible measurement results
        private double[] timeBuffer;
        private double[] currentBuffer;
        private double[] voltageBuffer;

        // Track if buffers are rented from ArrayPool
        private bool timeBufferRented = false;
        private bool currentBufferRented = false;
        private bool voltageBufferRented = false;

        private bool recalibrate = false;

        private int lastEventWriteIndex = 0;
        private Guid _sessionGuid = Guid.Empty; // Session ID for tracking measurements

        // Add for async event queue
        private readonly Queue<MeasurementEventArgs> _eventQueue = new Queue<MeasurementEventArgs>();
        private Task _eventProcessingTask = Task.CompletedTask;
        private readonly object _eventQueueLock = new object();
        private CancellationTokenSource _eventQueueCts = new CancellationTokenSource();

        /// <summary>
        /// Indicates whether the sensor is configured to measure both voltage and current,
        /// or only current. Affects value computation and storage.
        /// </summary>
        public bool MeasuresVoltage { get; set; }

        /// <summary>
        /// Returns the number of measurements this sensor makes.
        /// </summary>
        public int NumberOfMeasurements => MeasuresVoltage ? 2 : 1;

        /// <summary>
        /// Gets a value indicating whether the offset calibration has been applied.
        /// </summary>
        public bool IsNulled => config.IsOffsetCalibrated;

        /// <summary>
        /// Initializes the SensorMeasurement class with sensor configuration and mode.
        /// </summary>
        /// <param name="config">Configuration object that determines scaling, conversion, etc.</param>
        /// <param name="measuresVoltage">Set to true if sensor measures both voltage and current, false for current-only sensors.</param>
        public SensorMeasurement (string sensorName, SensorConfiguration config, bool measuresVoltage = true)
        {
            this.sensorName = sensorName;
            this.config = config;
            this.MeasuresVoltage = measuresVoltage;
            this.time = 0.0;

            currentAverage = new MovingAverageCalculator();
            voltageAverage = new MovingAverageCalculator();

            updateSamplingRateChange();

            // Start stopwatch for total measurement time
            measurementStopwatch.Restart();

            this.config.OnRemoteConfigurationChanged += (sender, e) =>
            {
                OnRemoteConfigurationChanged?.Invoke(this, e);
            };
            this.config.OnSensorConfigurationChanged += (sender, e) =>
            {
                OnSensorConfigurationChanged?.Invoke(this, GetUserInputDTO());
            };
        }

        /// <summary>
        /// Initializes the SensorMeasurement class with sensor configuration and number of measurements.
        /// </summary>
        /// <param name="config">Configuration object that determines scaling, conversion, etc.</param>
        /// <param name="numberOfMeasurements">Number of measurements (1 for current only, 2 for current and voltage).</param>
        /// <exception cref="ArgumentException">Thrown if the number of measurements is less than 1 or greater than 2.</exception>
        public SensorMeasurement (string sensorName, SensorConfiguration config, int numberOfMeasurements) : this(sensorName, config, numberOfMeasurements == 2) // Calls constructor above
        {
            if (numberOfMeasurements < 1 || numberOfMeasurements > 2)
                throw new ArgumentException("Number of measurements must be 1 or 2.");
        }

        private void updateSamplingRateChange ()
        {
            lock (lockObj)
            {
                if (Ts != config.Ts)
                {
                    ReturnBuffersToPool();
                    Ts = config.Ts;
                    bufferSize = (int)(config.SamplingRateHz * maxBufferTimeInSeconds);

                    timeBuffer = ArrayPool<double>.Shared.Rent(bufferSize);
                    timeBufferRented = true;
                    currentBuffer = ArrayPool<double>.Shared.Rent(bufferSize);
                    currentBufferRented = true;
                    if (MeasuresVoltage)
                    {
                        voltageBuffer = ArrayPool<double>.Shared.Rent(bufferSize);
                        voltageBufferRented = true;
                    }
                    else
                    {
                        voltageBuffer = null;
                        voltageBufferRented = false;
                    }
                }

                int averagingSamples = (int)(averagingTimeInSeconds * config.SamplingRateHz);

                if (averagingSamples > bufferSize)
                {
                    averagingSamples = bufferSize;
                }
                if (averagingSamples < 1)
                {
                    averagingSamples = 1;
                }
                averagingTimeInSeconds = averagingSamples / config.SamplingRateHz;

                currentAverage.SetSize(averagingSamples);
                voltageAverage.SetSize(averagingSamples);

                numberOfSamplesForUpdate = (int)(updateIntervalInSeconds * config.SamplingRateHz);
            }
        }

        /// <summary>
        /// Adds a new data point (raw ADC values), converts them, and stores the results.
        /// Thread-safe.
        /// </summary>
        /// <param name="voltageAdc">Raw ADC value for voltage input (ignored if MeasuresVoltage is false).</param>
        /// <param name="currentAdc">Raw ADC value for current input.</param>
        public void AddMeasurement (int voltageAdc, int currentAdc, Guid sessionGuid)
        {
            if (_sessionGuid == sessionGuid || _sessionGuid == Guid.Empty)
            {

                lock (lockObj)
                {
                    processCurrentMeasurement(currentAdc);

                    // Convert and store voltage if applicable
                    if (MeasuresVoltage)
                    {
                        processVoltageMeasurement(voltageAdc);
                    }

                    IncrementValues();

                    if (validCount >= bufferSize)
                    {
                        validCount = bufferSize; // Prevent overflow
                    }
                }
            }

            if (_sessionGuid == sessionGuid || _sessionGuid == Guid.Empty)
            {
                FireMeasurementUpdatedEvent(sessionGuid);
            }
        }

        private void processCurrentMeasurement (int currentAdc)
        {
            // Convert and store current
            double actualCurrent = config.ConvertToCurrent(currentAdc);
            currentAverage.AddValue(actualCurrent);
            timeBuffer[writeIndex] = time;
            currentBuffer[writeIndex] = actualCurrent;

        }

        private void IncrementValues ()
        {
            writeIndex = (writeIndex + 1) % bufferSize;
            validCount++;
            sampleCount++;
            // Calculate time of next sample
            time += Ts;
        }

        private void processVoltageMeasurement (int voltageAdc)
        {
            double actualVoltage = MeasuresVoltage ? config.ConvertToVoltage(voltageAdc) : 0.0;
            voltageAverage.AddValue(actualVoltage);
            voltageBuffer[writeIndex] = actualVoltage;
        }

        /// <summary>
        /// Adds multiple data points (raw ADC values), converts them, and stores the results.
        /// Thread-safe and optimized for batch updates.
        /// </summary>
        /// <param name="currentValues">Array of raw ADC values for current input.</param>
        /// <param name="voltageValues">Array of raw ADC values for voltage input (ignored if MeasuresVoltage is false).</param>
        public void AddMeasurements (ReadOnlySpan<ushort> currentValues, ReadOnlySpan<ushort> voltageValues, Guid sessionGuid, ulong? sampleCounterStart = null, uint? sampleRateHz = null)
        {
            if (currentValues == null)
                throw new ArgumentNullException(nameof(currentValues));
            int count = currentValues.Length;

            if (count == 0)
                return; // No measurements to process

            if (MeasuresVoltage && voltageValues == null)
                throw new ArgumentNullException(nameof(voltageValues));

            if (MeasuresVoltage && count != voltageValues.Length)
                throw new ArgumentException("Current and voltage arrays must have the same length.");

            if (currentBuffer == null || (MeasuresVoltage && voltageBuffer == null))
                RestartMeasurement(sessionGuid);

            if (_sessionGuid == sessionGuid || _sessionGuid == Guid.Empty)
            {
                lock (lockObj)
                {
                    UpdateSensorCounterScale(sampleCounterStart, count);

                    if (MeasuresVoltage) // Condition is at the top to increase performance (only one condition per set, not one condition per value)
                    {
                        for (int i = 0; i < count; i++)
                        {
                            ApplySensorTimestampIfAvailable(i, sampleCounterStart, sampleRateHz);
                            processVoltageMeasurement(voltageValues[i]);
                            processCurrentMeasurement(currentValues[i]);

                            IncrementValues();
                        }
                    }
                    else
                    {
                        for (int i = 0; i < count; i++)
                        {
                            ApplySensorTimestampIfAvailable(i, sampleCounterStart, sampleRateHz);
                            processCurrentMeasurement(currentValues[i]);

                            IncrementValues();
                        }
                    }

                    if (validCount >= bufferSize)
                    {
                        validCount = bufferSize; // Prevent overflow
                    }
                }
                if (currentAverage.isFull && recalibrate)
                {
                    ToggleZeroOffsets();
                    recalibrate = false;
                }



            }

            if (_sessionGuid == sessionGuid || _sessionGuid == Guid.Empty)
            {
                FireMeasurementUpdatedEvent(sessionGuid);
            }
        }

        /// <summary>
        /// Toggles the zero offset state for both voltage and current.
        /// If currently active, it disables offsets; otherwise, it sets the offsets to the current means.
        /// Thread-safe.
        /// </summary>
        public void ToggleZeroOffsets ()
        {
            bool doReset;
            double vOffset = 0, cOffset = 0;

            lock (lockObj)
            {
                doReset = config.IsOffsetCalibrated;
                if (!doReset)
                {
                    cOffset = currentAverage.GetMean();
                    vOffset = voltageAverage.GetMean();
                }
            }

            // Call config methods outside the lock to avoid deadlocks
            if (doReset)
            {
                config.ResetOffset();
            }
            else
            {
                config.SetOffset(cOffset, vOffset);
            }

            currentAverage.Clear();
            voltageAverage.Clear();
        }

        /// <summary>
        /// Resets all measurements and time tracking.
        /// Thread-safe.
        /// </summary>
        public void RestartMeasurement (Guid sessionGuid)
        {
            lock (lockObj)
            {
                _sessionGuid = sessionGuid; // Update session ID for tracking measurements

                time = 0.0;
                sensorTimeReferenceInitialized = false;
                sensorCounterReference = 0;
                sensorCounterUnitsPerSample = 1.0;
                previousSensorFrameCounterStart = null;
                previousSensorFrameSampleCount = 0;
                pcTimeReferenceSeconds = 0.0;
                writeIndex = 0;
                validCount = 0;
                sampleCount = 0;
                lastEventWriteIndex = 0;
                updateIntervalInSeconds = 0.1; // Reset to default update interval

                int oldBufferSize = bufferSize;
                updateSamplingRateChange();

                voltageAverage.Clear();
                currentAverage.Clear();

                // Reset and start the stopwatch for a new measurement session
                measurementStopwatch.Restart();
            }

            // Clear the event queue and cancel any pending event processing
            lock (_eventQueueLock)
            {
                _eventQueue.Clear();
                _eventQueueCts.Cancel();
                _eventQueueCts.Dispose();
                _eventQueueCts = new CancellationTokenSource();
                _eventProcessingTask = Task.CompletedTask;
            }
        }

        private void ReturnBuffersToPool ()
        {
            if (timeBufferRented && timeBuffer != null)
            {
                ArrayPool<double>.Shared.Return(timeBuffer, clearArray: true);
                timeBuffer = null;
                timeBufferRented = false;
            }
            if (currentBufferRented && currentBuffer != null)
            {
                ArrayPool<double>.Shared.Return(currentBuffer, clearArray: true);
                currentBuffer = null;
                currentBufferRented = false;
            }
            if (voltageBufferRented && voltageBuffer != null)
            {
                ArrayPool<double>.Shared.Return(voltageBuffer, clearArray: true);
                voltageBuffer = null;
                voltageBufferRented = false;
            }
        }

        /// <summary>
        /// Sets the session GUID for tracking measurements.
        /// </summary>
        /// <param name="sessionGuid">The session ID to be set for tracking measurements.</param>
        public void SetSessionGuid (Guid sessionGuid)
        {
            lock (lockObj)
            {
                _sessionGuid = sessionGuid; // Update session ID for tracking measurements
            }
        }

        /// <summary>
        /// Applies user input to the sensor configuration.
        /// </summary>
        /// <param name="userInput">The user input data transfer object containing configuration changes.</param>
        public void ApplyUserInput (UserInputDTO userInput)
        {
            if (userInput.IsNulled != config.IsOffsetCalibrated)
            {
                ToggleZeroOffsets();
            }
            if (!string.IsNullOrEmpty(userInput.SensorName) && userInput.SensorName != sensorName)
            {
                sensorName = userInput.SensorName;
            }
            // Ensure maxPlotTimeInSeconds is never greater than the supported live history.
            double requestedMaxPlotTime = userInput.MaxPlotTime;
            double maxAllowedPlotTime = maxPlotTimeLimitInSeconds;
            if (requestedMaxPlotTime > maxAllowedPlotTime)
                maxPlotTimeInSeconds = maxAllowedPlotTime;
            else
                maxPlotTimeInSeconds = requestedMaxPlotTime;

            if (userInput.AveragingTime != averagingTimeInSeconds)
            {
                averagingTimeInSeconds = userInput.AveragingTime;
                updateSamplingRateChange();
            }
            config.ApplyUserInput(userInput);
        }

        public UserInputDTO GetUserInputDTO ()
        {
            var result = config.ToDTO();
            result.SensorName = sensorName;
            result.MeasuresVoltage = MeasuresVoltage;
            result.MaxPlotTime = maxPlotTimeInSeconds;
            result.AveragingTime = averagingTimeInSeconds;
            return result;
        }

        /// <summary>
        /// Replaces all NaN values in the array with the previous non-NaN value.
        /// Optimized for the case where NaNs are rare.
        /// Returns the number of NaNs replaced.
        /// </summary>
        private int ReplaceNaNsWithPrevious (double[] array)
        {
            if (array == null || array.Length == 0)
                return 0;

            int nanCount = 0;
            int i = 0;
            // Find the first non-NaN value and fill leading NaNs
            while (i < array.Length && double.IsNaN(array[i]))
                i++;

            if (i == array.Length)
                return array.Length; // All values are NaN

            double lastValid = array[i];
            for (int j = 0; j < i; j++)
            {
                array[j] = lastValid;
                nanCount++;
            }

            // Replace NaNs with last valid value
            for (; i < array.Length; i++)
            {
                if (double.IsNaN(array[i]))
                {
                    array[i] = lastValid;
                    nanCount++;
                }
                else
                {
                    lastValid = array[i];
                }
            }
            return nanCount;
        }

        /// <summary>
        /// Event handler for measurement updates.
        /// Optimized to avoid unnecessary work after a reset.
        /// </summary>
        private void FireMeasurementUpdatedEvent (Guid sessionGuid)
        {
            var swPrepare = System.Diagnostics.Stopwatch.StartNew();
            MeasurementEventArgs eventArgs = null;

            double lastTimeBufferValue = 0.0; // Used to compare actual vs. calculated time

            // Early return if session GUID does not match
            lock (lockObj)
            {
                if (_sessionGuid != sessionGuid && _sessionGuid != Guid.Empty)
                    return;

                // Early return if not enough new samples
                if (sampleCount < numberOfSamplesForUpdate)
                    return;

                // Calculate new data since last event
                int newCount = (writeIndex - lastEventWriteIndex + bufferSize) % bufferSize;
                if (newCount == 0 && validCount == bufferSize)
                    newCount = bufferSize; // Buffer wrapped, all data is new

                int logStartIndex = lastEventWriteIndex;
                if (newCount > MaxLogSamplesPerUpdate)
                {
                    newCount = MaxLogSamplesPerUpdate;
                    logStartIndex = (writeIndex - newCount + bufferSize) % bufferSize;
                    Debug.WriteLine("Measurement logging fell behind; keeping the newest samples to avoid a large catch-up allocation.");
                }

                ExtractBufferSegment(newCount, logStartIndex, out double[] logTime, out double[] logCurrent, out double[] logVoltage);

                // Extract PlotData: most recent N samples, where N = maxPlotTimeInSeconds * config.SamplingRateHz
                int plotCount = (int)(maxPlotTimeInSeconds * config.SamplingRateHz);
                if (plotCount > validCount)
                    plotCount = validCount;
                if (plotCount < 0)
                    plotCount = 0;
                ExtractBufferSegmentForPlot(plotCount, out double[] plotTime, out double[] plotCurrent, out double[] plotVoltage);

                // --- Compute invalid data percentages while replacing NaNs ---
                int currentNaNCount = ReplaceNaNsWithPrevious(plotCurrent); // Replace NaNs with previous values
                int voltageNaNCount = 0;
                if (MeasuresVoltage)
                {
                    voltageNaNCount = ReplaceNaNsWithPrevious(plotVoltage); // Replace NaNs with previous values
                }

                double invalidCurrentPercentage = (plotCurrent.Length > 0) ? (100.0 * currentNaNCount / plotCurrent.Length) : 0.0;
                double invalidVoltagePercentage = (MeasuresVoltage && plotVoltage != null && plotVoltage.Length > 0)
                    ? (100.0 * voltageNaNCount / plotVoltage.Length)
                    : double.NaN;

                // Keep logged CSV data consistent with the plotted data: replace invalid
                // conversion results with the last valid sample before handing data to the logger.
                ReplaceNaNsWithPrevious(logCurrent);
                if (MeasuresVoltage)
                    ReplaceNaNsWithPrevious(logVoltage);

                lastEventWriteIndex = writeIndex;


                // --- Print actual vs calculated time for the entire measurement ---
                // Compare the last value of the time buffer (latest measurement time) with the stopwatch
                lock (lockObj)
                {
                    if (validCount > 0)
                    {
                        // The last written index is (writeIndex - 1 + bufferSize) % bufferSize
                        int lastIdx = (writeIndex - 1 + bufferSize) % bufferSize;
                        lastTimeBufferValue = timeBuffer[lastIdx];
                    }
                }

                double pcElapsedSeconds = measurementStopwatch.Elapsed.TotalSeconds;
                double referencePcElapsedSeconds = sensorTimeReferenceInitialized
                    ? pcElapsedSeconds - pcTimeReferenceSeconds
                    : pcElapsedSeconds;
                double timeDeviation = lastTimeBufferValue - referencePcElapsedSeconds;
                eventArgs = new MeasurementEventArgs(sessionGuid)
                {
                    SensorName = sensorName,
                    TimeDeviation = timeDeviation,
                    TimeDeviationPercentage = (lastTimeBufferValue > 0) ? (100.0 * Math.Abs(timeDeviation) / lastTimeBufferValue) : double.NaN,
                    LogData = new MeasurementData(logTime, logVoltage, logCurrent),
                    PlotData = new MeasurementData(plotTime, plotVoltage, plotCurrent),
                    InvalidCurrentPercentage = invalidCurrentPercentage,
                    InvalidVoltagePercentage = invalidVoltagePercentage,
                    AverageCurrent = currentAverage.GetMean(),
                    AverageVoltage = MeasuresVoltage ? voltageAverage.GetMean() : double.NaN,
                    CurrentLimits = config.CurrentLimits,
                    VoltageLimits = MeasuresVoltage ? config.VoltageLimits : null
                };

                // Remove all full intervals at once
                sampleCount %= numberOfSamplesForUpdate;
                if (_sessionGuid != sessionGuid && _sessionGuid != Guid.Empty)
                    return;
            }
            swPrepare.Stop();
            var swFire = System.Diagnostics.Stopwatch.StartNew();

            if (eventArgs != null)
            {
                // Queue the event for async processing (mainly to not increase the intervall time when initializing the plots)
                EnqueueMeasurementEvent(eventArgs);

                //// Fire the event
                //OnMeasurementUpdated?.Invoke(this, eventArgs);
            }
            swFire.Stop();

            // Print both durations to the console
            //Console.WriteLine($"Prepare time: {swPrepare.Elapsed.TotalMilliseconds} ms, Fire time: {swFire.Elapsed.TotalMilliseconds} ms");


            //double actualElapsedMs = measurementStopwatch.Elapsed.TotalMilliseconds;
            //Console.WriteLine($"[SensorMeasurement] Last time buffer value: {lastTimeBufferValue:F2} s, Actual elapsed time: {actualElapsedMs / 1000.0:F2} s");
            //Console.WriteLine($"Time deviation: {(lastTimeBufferValue - actualElapsedMs / 1000.0):F2} ");

            // Only update interval if the new value differs significantly
            UpdateUpdateInterval(Math.Max(swPrepare.Elapsed.TotalSeconds, swFire.Elapsed.TotalSeconds));
        }

        // Add this method for async, ordered event firing
        private void EnqueueMeasurementEvent (MeasurementEventArgs eventArgs)
        {
            lock (_eventQueueLock)
            {
                _eventQueue.Enqueue(eventArgs);
                if (_eventProcessingTask.IsCompleted)
                {
                    _eventProcessingTask = Task.Run(() => ProcessEventQueueAsync(_eventQueueCts.Token));
                }
            }
        }

        private async Task ProcessEventQueueAsync (CancellationToken token)
        {
            while (true)
            {
                MeasurementEventArgs args = null;
                lock (_eventQueueLock)
                {
                    if (_eventQueue.Count == 0)
                        break;
                    args = _eventQueue.Dequeue();
                }
                try
                {
                    if (token.IsCancellationRequested)
                        break;
                    // Fire event on thread pool, but await to preserve order
                    await Task.Run(() => OnMeasurementUpdated?.Invoke(this, args));
                }
                catch (Exception ex)
                {
                    // Optionally log exception
                    Console.WriteLine($"Exception in OnMeasurementUpdated: {ex}");
                }
            }
        }

        /// <summary>
        /// Updates updateIntervalInSeconds and numberOfSamplesForUpdate based on measured event time.
        /// Now decays slowly to the minimum value instead of jumping directly.
        /// Thread-safe: all accesses are protected by lockObj.
        /// </summary>
        /// <param name="measuredTimeSeconds">The measured time in seconds.</param>
        private void UpdateUpdateInterval (double measuredTimeSeconds)
        {
            lock (lockObj)
            {
                double targetInterval = Math.Max(measuredTimeSeconds * safetyFactor, minimumUpdateTime);

                // If the new interval is higher, update immediately (be responsive to load)
                if (targetInterval > updateIntervalInSeconds)
                {
                    updateIntervalInSeconds = targetInterval;
                }
                // If the new interval is lower, decay slowly toward the minimum (e.g., exponential decay)
                else if (targetInterval < updateIntervalInSeconds)
                {
                    // Decay factor: adjust this for how quickly you want to approach the minimum (0.8 = 20% per update)
                    const double decayFactor = 0.8;
                    updateIntervalInSeconds = updateIntervalInSeconds * decayFactor + targetInterval * (1 - decayFactor);

                    // Clamp to minimum
                    if (updateIntervalInSeconds < minimumUpdateTime)
                        updateIntervalInSeconds = minimumUpdateTime;
                }

                // Only update numberOfSamplesForUpdate if the interval changed significantly
                int newNumberOfSamples = (int)(updateIntervalInSeconds * config.SamplingRateHz);
                if (Math.Abs(numberOfSamplesForUpdate - newNumberOfSamples) > 0)
                {
                    Console.WriteLine($"Update interval changed to {updateIntervalInSeconds} seconds.");
                    numberOfSamplesForUpdate = newNumberOfSamples;
                    if (numberOfSamplesForUpdate < 1)
                        numberOfSamplesForUpdate = 1;
                }
            }
        }

        /// <summary>
        /// Extracts a segment of the buffer for the most recent 'count' samples.
        /// </summary>
        private void ExtractBufferSegment (int count, out double[] times, out double[] currents, out double[] voltages)
        {
            ExtractBufferSegment(count, (writeIndex - count + bufferSize) % bufferSize, out times, out currents, out voltages);
        }

        /// <summary>
        /// Extracts a linear segment of data from internal circular buffers starting from the given index.
        /// Handles wraparound automatically. Returns freshly allocated arrays.
        /// </summary>
        /// <param name="count">Number of samples to extract.</param>
        /// <param name="startIndex">Index in the circular buffer where extraction starts.</param>
        /// <param name="times">Output array with time values.</param>
        /// <param name="currents">Output array with current values.</param>
        /// <param name="voltages">Output array with voltage values, if voltage is measured; otherwise null.</param>
        private void ExtractBufferSegment (int count, int startIndex, out double[] times, out double[] currents, out double[] voltages)
        {
            // Allocate output arrays
            times = new double[count];
            currents = new double[count];
            voltages = MeasuresVoltage ? new double[count] : null;

            // Determine how many elements can be copied linearly before wrapping
            int tailLength = bufferSize - startIndex;
            int copyFirst = Math.Min(count, tailLength);
            int copySecond = count - copyFirst;

            // Copy first block (no wraparound)
            Array.Copy(timeBuffer, startIndex, times, 0, copyFirst);
            Array.Copy(currentBuffer, startIndex, currents, 0, copyFirst);
            if (MeasuresVoltage)
                Array.Copy(voltageBuffer, startIndex, voltages, 0, copyFirst); // voltages! because null already ruled out

            // Copy second block (wrapped part from start of buffer)
            if (copySecond > 0)
            {
                Array.Copy(timeBuffer, 0, times, copyFirst, copySecond);
                Array.Copy(currentBuffer, 0, currents, copyFirst, copySecond);
                if (MeasuresVoltage)
                    Array.Copy(voltageBuffer, 0, voltages, copyFirst, copySecond);
            }
        }

        private void ApplySensorTimestampIfAvailable (int sampleOffset, ulong? sampleCounterStart, uint? sampleRateHz)
        {
            if (!sampleCounterStart.HasValue)
                return;

            double activeSamplingRateHz = config.SamplingRateHz;
            if (activeSamplingRateHz <= 0)
            {
                if (!sampleRateHz.HasValue || sampleRateHz.Value == 0)
                    return;

                activeSamplingRateHz = sampleRateHz.Value;
            }

            double absoluteSensorCounter = sampleCounterStart.Value + sampleOffset * sensorCounterUnitsPerSample;
            if (!sensorTimeReferenceInitialized)
            {
                sensorCounterReference = sampleCounterStart.Value;
                pcTimeReferenceSeconds = measurementStopwatch.Elapsed.TotalSeconds;
                sensorTimeReferenceInitialized = true;
            }

            double relativeSampleIndex = (absoluteSensorCounter - sensorCounterReference) / sensorCounterUnitsPerSample;
            time = relativeSampleIndex / activeSamplingRateHz;
        }

        private void UpdateSensorCounterScale (ulong? sampleCounterStart, int sampleCount)
        {
            if (!sampleCounterStart.HasValue || sampleCount <= 0)
                return;

            if (previousSensorFrameCounterStart.HasValue && previousSensorFrameSampleCount > 0)
            {
                ulong previousStart = previousSensorFrameCounterStart.Value;
                if (sampleCounterStart.Value > previousStart)
                {
                    ulong counterDelta = sampleCounterStart.Value - previousStart;
                    double observedUnitsPerSample = counterDelta / (double)previousSensorFrameSampleCount;

                    if (observedUnitsPerSample >= 0.5 && observedUnitsPerSample <= 1000000)
                        sensorCounterUnitsPerSample = observedUnitsPerSample;
                }
            }

            previousSensorFrameCounterStart = sampleCounterStart.Value;
            previousSensorFrameSampleCount = sampleCount;
        }

        private void ExtractBufferSegmentForPlot (int sourceCount, out double[] times, out double[] currents, out double[] voltages)
        {
            if (sourceCount <= MaxPlotPointsPerUpdate)
            {
                ExtractBufferSegment(sourceCount, (writeIndex - sourceCount + bufferSize) % bufferSize, out times, out currents, out voltages);
                return;
            }

            int outputCount = MaxPlotPointsPerUpdate;
            times = new double[outputCount];
            currents = new double[outputCount];
            voltages = MeasuresVoltage ? new double[outputCount] : null;

            int sourceStartIndex = (writeIndex - sourceCount + bufferSize) % bufferSize;
            double step = (double)(sourceCount - 1) / (outputCount - 1);

            for (int i = 0; i < outputCount; i++)
            {
                int sourceOffset = (int)Math.Round(i * step);
                int sourceIndex = (sourceStartIndex + sourceOffset) % bufferSize;

                times[i] = timeBuffer[sourceIndex];
                currents[i] = currentBuffer[sourceIndex];
                if (MeasuresVoltage)
                    voltages[i] = voltageBuffer[sourceIndex];
            }
        }

        /// <summary>
        /// Updates the number of measurements to be taken.
        /// </summary>
        /// <param name="amount">The desired number of measurements (1 for current only, 2 for current and voltage).</param>
        /// <returns>True if the measurement type was changed, false otherwise.</returns>
        /// <exception cref="ArgumentException">Thrown if the amount is less than 1.</exception>
        public bool UpdateMeasurementCount (int amount)
        {
            if (amount < 1)
                throw new ArgumentException("Amount of measurements must be greater than 0.");
            if (amount != NumberOfMeasurements)
            {
                MeasuresVoltage = !MeasuresVoltage; // Toggle the measurement type

                RestartMeasurement(_sessionGuid); // Reset the measurement buffers

                return true; // Indicate that the measurement type has changed
            }
            else
            {
                return false; // No change in measurement type
            }
        }

        /// <summary>
        /// Updates the sensor status with new frequency and PGA gain values.
        /// </summary>
        /// <param name="frequency">The frequency to set for the sensor.</param>
        /// <param name="pgaGain">The PGA gain to set for the sensor.</param>
        public void UpdateSensorStatus (Guid sessionGuid, int? frequency = null, int? pgaGain = null, bool sync = false)
        {
            lock (lockObj)
            {
                config.ConfirmRemoteChange(frequency, pgaGain);
            }

            if (frequency.HasValue || sync == true)
            {
                RestartMeasurement(_sessionGuid);
                if (config.IsOffsetCalibrated)
                {
                    recalibrate = true;
                    ToggleZeroOffsets();
                }
            }
        }
        public void Dispose ()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        protected virtual void Dispose (bool disposing)
        {
            if (disposing)
            {
                // Unsubscribe all event handlers
                OnMeasurementUpdated = null;
                OnRemoteConfigurationChanged = null;
                OnSensorConfigurationChanged = null;

                // Clear buffers and references
                lock (lockObj)
                {
                    ReturnBuffersToPool();

                    // Clear moving averages
                    currentAverage?.Clear();
                    voltageAverage?.Clear();
                }

                // Dispose of event queue resources
                lock (_eventQueueLock)
                {
                    _eventQueueCts.Cancel();
                    _eventQueueCts.Dispose();
                }
            }
            // No unmanaged resources to release
        }

        // Optional: If you ever add unmanaged resources, add a finalizer
        // ~SensorMeasurement()
        // {
        //     Dispose(false);
        // }
    }
}
