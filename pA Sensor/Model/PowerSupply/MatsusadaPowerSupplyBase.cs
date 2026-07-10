using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace pA_Sensor.Model.PowerSupply
{

    /// <summary>
    /// Base class for MatsusadaPowerSupply and its mock, containing all logic except hardware access.
    /// </summary>
    public abstract class MatsusadaPowerSupplyBase : IPowerSupply
    {
        // --- Thread safety lock ---
        private readonly object _syncRoot = new object();

        // --- Backing fields for properties ---
        protected bool _isConnected = false;
        protected bool _isRemoteEnabled = false;
        protected bool _isSequenceLoaded = false;
        protected bool _isTaskRunning = false;

        public bool IsConnected
        {
            get { lock (_syncRoot) { return _isConnected; } }
            set { setConnected(value); }
        }

        protected virtual void setConnected (bool value)
        {
            lock (_syncRoot)
            {
                if (_isConnected != value)
                {
                    _isConnected = value;
                }
            }
            var handler = StateChanged;
            if (handler != null)
                handler(this, new StateChangedEventArgs(_isConnected, _isRemoteEnabled, _isSequenceLoaded, _isTaskRunning));
        }

        public bool IsRemoteEnabled
        {
            get { lock (_syncRoot) { return _isRemoteEnabled; } }
            set { setRemoteEnabled(value); }
        }

        protected virtual void setRemoteEnabled (bool value)
        {
            lock (_syncRoot)
            {
                if (_isRemoteEnabled != value)
                {
                    if (!_isConnected)
                        throw new InvalidOperationException("Device has to be connected before setting up remote access.");
                    _isRemoteEnabled = value;
                }
            }
            var handler = StateChanged;
            if (handler != null)
                handler(this, new StateChangedEventArgs(_isConnected, _isRemoteEnabled, _isSequenceLoaded, _isTaskRunning));
        }

        public bool IsSequenceLoaded
        {
            get { lock (_syncRoot) { return _isSequenceLoaded; } }
            set { setSequenceLoaded(value); }
        }

        protected virtual void setSequenceLoaded (bool value)
        {
            lock (_syncRoot)
            {
                if (_isSequenceLoaded != value)
                {
                    _isSequenceLoaded = value;
                }
            }
            var handler = StateChanged;
            if (handler != null)
                handler(this, new StateChangedEventArgs(_isConnected, _isRemoteEnabled, _isSequenceLoaded, _isTaskRunning));
        }

        public bool IsSequenceRunning
        {
            get { lock (_syncRoot) { return _isTaskRunning; } }
            set { setTaskRunning(value); }
        }

        protected virtual void setTaskRunning (bool value)
        {
            lock (_syncRoot)
            {
                if (_isTaskRunning != value)
                {
                    if (!_isRemoteEnabled)
                        throw new InvalidOperationException("Remote access has to be established before starting a sequence.");
                    if (!_isSequenceLoaded)
                        throw new InvalidOperationException("Sequence has to be loaded before starting a sequence.");
                    _isTaskRunning = value;
                }
            }
            var handler = StateChanged;
            if (handler != null)
                handler(this, new StateChangedEventArgs(_isConnected, _isRemoteEnabled, _isSequenceLoaded, _isTaskRunning));
        }

        protected List<PowerSupplyElement> elementsList = new List<PowerSupplyElement>();
        protected Task dataProcessingTask;
        protected const double CONST_DELAY = 50;
        protected const double CONST_CYCLE_TIME = 100;
        protected Stopwatch timer = new Stopwatch();
        protected int updateInterval = 200;

        // --- Events ---
        public event PropertyChangedEventHandler PropertyChanged;
        public event EventHandler<OperationCompletedEventArgs> OperationCompleted;
        public event EventHandler<ErrorEventArgs> ErrorOccurred;
        public event EventHandler<ChartUpdateEventArgs> ChartUpdated;
        public event EventHandler<ListUpdateEventArgs> ListUpdated;
        public event EventHandler<TimerLabelUpdateEventArgs> TimerLabelUpdated;
        public event EventHandler<ProfileLoadedEventArgs> ProfileLoaded;
        public event EventHandler<StateChangedEventArgs> StateChanged;

        public virtual void StartSequence ()
        {
            lock (_syncRoot)
            {
                if (_isTaskRunning)
                    return;
                setTaskRunning(true);
                timer.Restart();
            }
            OnOperationCompleted(OperationType.StartSequence, true, "Sequence started.");
            dataProcessingTask = Task.Run(() => ProcessData());
        }

        public virtual void StopSequence ()
        {
            lock (_syncRoot)
            {
                setTaskRunning(false);
            }
            dataProcessingTask?.Wait(500);

            OnOperationCompleted(OperationType.StopSequence, true, "Sequence stopped.");
        }

        public virtual void LoadProfile (string filePath)
        {
            try
            {
                var newElements = ReadCSV(filePath);
                lock (_syncRoot)
                {
                    elementsList = newElements;
                }
                OnOperationCompleted(OperationType.LoadProfile, true, "Profile loaded.");
                // Fire ProfileLoaded event with the loaded profile data
                List<(double, double, double)> profile;
                lock (_syncRoot)
                {
                    profile = elementsList.Select(e => (e.Voltage, e.Duration, e.Rampspeed)).ToList();
                }
                setSequenceLoaded(true);
                var handler = ProfileLoaded;
                if (handler != null)
                    handler(this, new ProfileLoadedEventArgs(profile));
            }
            catch (Exception ex)
            {
                OnErrorOccurred(ex);
            }
        }

        public virtual async Task<bool> EnableRemote ()
        {
            int milliseconds = 200;
            bool isSuccessful = true;
            List<string> commands = new List<string>
            {
                "#1 REN\r\n",
                "#1 ICN 100\r\n",
                "#1 RST\r\n",
                "#1 SW1\r\n"
            };

            foreach (var command in commands)
            {
                int ret;
                lock (_syncRoot)
                {
                    ret = SendCommand(command);
                }
                OnOperationCompleted(OperationType.WriteCommand, ret == 0, command.Trim());
                await Task.Delay(milliseconds);
            }

            if (isSuccessful)
                setRemoteEnabled(true);
            return isSuccessful;
        }

        public virtual void DisableRemote ()
        {
            string wdata;
            double x = calcOutputPercentage(0);
            wdata = "#1 VCN " + x.ToString("0.##") + "\r\n";
            wdata = wdata.Replace(',', '.');
            lock (_syncRoot)
            {
                SendCommand(wdata);
                wdata = "#1 GTL\r\n";
                SendCommand(wdata);
                setTaskRunning(false);
                setRemoteEnabled(false);
            }
            OnOperationCompleted(OperationType.DisableRemote, true, "Output disabled.");
        }

        private static double calcOutputPercentage (double targetV)
        {
            return targetV * 100 / 70;
        }

        public virtual void Open ()
        {
            // Default: do nothing, must be overridden in derived classes
            throw new NotImplementedException("Open() must be implemented in derived class.");
        }

        public virtual void Close ()
        {
            // Default: do nothing, must be overridden in derived classes
            throw new NotImplementedException("Close() must be implemented in derived class.");
        }

        protected virtual List<PowerSupplyElement> ReadCSV (string filePath)
        {
            List<PowerSupplyElement> result = new List<PowerSupplyElement>();
            using (StreamReader reader = new StreamReader(filePath))
            {
                string headerLine = reader.ReadLine();
                string[] headers = headerLine.Split(';');
                int voltageIndex = Array.IndexOf(headers, "Voltage");
                int durationIndex = Array.IndexOf(headers, "Duration");
                int rampIndex = Array.IndexOf(headers, "Speed");
                if (voltageIndex < 0 || durationIndex < 0 || rampIndex < 0)
                    throw new InvalidDataException("CSV header missing required columns.");

                while (!reader.EndOfStream)
                {
                    string line = reader.ReadLine();
                    if (string.IsNullOrWhiteSpace(line)) continue;
                    string[] values = line.Split(';');
                    var element = new PowerSupplyElement(
                        double.Parse(values[voltageIndex]),
                        double.Parse(values[durationIndex]),
                        double.Parse(values[rampIndex])
                    );
                    result.Add(element);
                }
            }
            return result;
        }

        protected virtual async Task ProcessData ()
        {
            try
            {
                while (true)
                {
                    bool running;
                    lock (_syncRoot)
                    {
                        running = _isTaskRunning;
                        if (!running) break;
                        timer.Start();
                    }
                    var cycleStopwatch = Stopwatch.StartNew();

                    int count;
                    lock (_syncRoot)
                    {
                        count = elementsList.Count;
                    }
                    for (int i = 0; i < count; i++)
                    {
                        var executionStopwatch = Stopwatch.StartNew();
                        PowerSupplyElement current, next = null;
                        lock (_syncRoot)
                        {
                            current = elementsList[i];
                            if (i < elementsList.Count - 1)
                                next = elementsList[i + 1];
                        }
                        if (next == null)
                            await ProcessElement(current);
                        else
                            await ProcessElement(current, next);
                        var executionTime = executionStopwatch.ElapsedMilliseconds;
                        var delay = executionTime < CONST_DELAY ? CONST_DELAY - executionTime : 0;
                        await Task.Delay((int)delay);
                    }

                    cycleStopwatch.Stop();
                    var cycleTime = cycleStopwatch.ElapsedMilliseconds;
                    var remainingDelay = Math.Max(0, CONST_CYCLE_TIME - cycleTime);
                    await Task.Delay((int)remainingDelay);

                    lock (_syncRoot)
                    {
                        setTaskRunning(false);
                    }
                }
            }
            catch (Exception ex)
            {
                OnErrorOccurred(ex);
            }
            finally
            {
                await Task.Delay((int)CONST_CYCLE_TIME); // Allow time for any final updates
                SendVoltage(0); // Reset voltage to 0

                lock (_syncRoot)
                {
                    setTaskRunning(false);
                    timer.Reset();
                }

                OnOperationCompleted(OperationType.StopSequence, true, "Sequence stopped.");
            }
        }

        protected virtual async Task ProcessElement (PowerSupplyElement current, PowerSupplyElement next = null)
        {
            double duration = current.Duration * 1000;
            double rampspeed = current.Rampspeed;
            var stopwatch = Stopwatch.StartNew();
            await HoldVoltage(current.Voltage, duration, stopwatch);
            if (next != null && current.Voltage < next.Voltage)
            {
                await RampUpVoltage(current.Voltage, next.Voltage, rampspeed, stopwatch);
            }
            stopwatch.Stop();
        }

        protected virtual async Task HoldVoltage (double voltage, double duration, Stopwatch stopwatch)
        {
            double counter = 0;
            while (stopwatch.Elapsed.TotalMilliseconds <= duration)
            {
                bool running;
                lock (_syncRoot)
                {
                    running = _isTaskRunning;
                }
                if (!running) break;

                counter += CONST_DELAY;
                SendVoltage(voltage, stopwatch.Elapsed, "Hold");
                await Task.Delay((int)CONST_DELAY);
            }
        }

        protected virtual async Task RampUpVoltage (double startVoltage, double targetVoltage, double rampspeed, Stopwatch stopwatch)
        {
            double timeToRamp = (targetVoltage - startVoltage) / rampspeed * 1000;
            var rampStopwatch = Stopwatch.StartNew();
            double counter = 0;
            while (rampStopwatch.Elapsed.TotalMilliseconds <= timeToRamp)
            {
                bool running;
                lock (_syncRoot)
                {
                    running = _isTaskRunning;
                }
                if (!running) break;

                double elapsedMilliseconds = rampStopwatch.Elapsed.TotalMilliseconds;
                double elapsedSeconds = elapsedMilliseconds / 1000.0;
                double currentVoltage = startVoltage + rampspeed * elapsedSeconds;
                counter += CONST_DELAY;
                SendVoltage(currentVoltage, stopwatch.Elapsed, "Ramp");
                await Task.Delay((int)CONST_DELAY);
            }
        }

        public virtual void SendVoltage (double voltage)
        {
            SendVoltage(voltage, null, null);
        }

        public virtual void SendVoltage (double voltage, TimeSpan? elapsed = null, string state = null)
        {
            string wdata;
            double x = calcOutputPercentage(voltage);
            wdata = "#1 VCN " + x.ToString("0.##") + "\r\n";
            wdata = wdata.Replace(',', '.');
            lock (_syncRoot)
            {
                SendCommand(wdata);
            }
            OnOperationCompleted(OperationType.Write, true, wdata.Trim());

            if (elapsed.HasValue && !string.IsNullOrEmpty(state))
                OnTimerLabelUpdated(elapsed.Value, state);

            double elapsedMs;
            lock (_syncRoot)
            {
                if (!timer.IsRunning)
                    timer.Start();
                elapsedMs = timer.Elapsed.TotalMilliseconds;
            }
            OnListUpdated(voltage, elapsedMs);
        }

        /// <summary>
        /// Send a command to the hardware or mock. Returns 0 for success.
        /// </summary>
        protected abstract int SendCommand (string data);

        // --- Event invokers ---
        protected virtual void OnPropertyChanged (string propertyName)
        {
            var handler = PropertyChanged;
            if (handler != null)
                handler(this, new PropertyChangedEventArgs(propertyName));
        }
        protected virtual void OnOperationCompleted (OperationType operation, bool success, string message = null)
        {
            var handler = OperationCompleted;
            if (handler != null)
                handler(this, new OperationCompletedEventArgs(operation, success, message));
        }
        protected virtual void OnErrorOccurred (Exception ex)
        {
            var handler = ErrorOccurred;
            if (handler != null)
                handler(this, new ErrorEventArgs(ex));
        }
        protected virtual void OnChartUpdated (double elapsedTime, double voltage)
        {
            var handler = ChartUpdated;
            if (handler != null)
                handler(this, new ChartUpdateEventArgs(elapsedTime, voltage));
        }
        protected virtual void OnListUpdated (double voltage, double elapsedTime)
        {
            double seconds = Math.Floor(elapsedTime / 1000);
            double milliseconds = elapsedTime % 1000;
            string voltageDurationStr = $"Voltage: {voltage:F2}kV, Elapsed Time: {seconds}s {milliseconds:F0}ms";
            var handler = ListUpdated;
            if (handler != null)
                handler(this, new ListUpdateEventArgs(voltageDurationStr));
            OnChartUpdated(elapsedTime, voltage);
        }
        protected virtual void OnTimerLabelUpdated (TimeSpan elapsed, string state)
        {
            var handler = TimerLabelUpdated;
            if (handler != null)
                handler(this, new TimerLabelUpdateEventArgs(elapsed, state));
        }
    }
}