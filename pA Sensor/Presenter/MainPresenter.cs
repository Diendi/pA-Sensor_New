using pA_Sensor.Model.Communication.CommunicationCoordinator;
using pA_Sensor.Model.Communication.SerialParser;
using pA_Sensor.Model.DataUtils;
using pA_Sensor.Model.Logger;
using pA_Sensor.Model.PlotManager;
using pA_Sensor.Model.PowerSupply;
using pA_Sensor.Model.Sensor;
using pA_Sensor.Presenter.ConfigurationUtils;
using pA_Sensor.View;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace pA_Sensor.Presenter
{
    public class MainPresenter
    {
        /// <summary>
        /// The view interface for the main form. This allows the presenter to interact with the GUI without being tightly coupled to it.
        /// </summary>
        private readonly IMainView view;
        /// <summary>
        /// The plot manager interface. This is responsible for managing the plots, including adding, updating, and removing them.
        /// </summary>
        private readonly IPlotManager plotManager;

        /// <summary>
        /// The logger interface. This is responsible for logging values and managing file paths.
        /// </summary>
        private readonly ILogger logg;

        /// <summary>
        /// The communication coordinator interface. This is responsible for coordinating communication between different components.
        /// </summary>
        private readonly ICommunicationCoordinator comCoor;

        /// <summary>
        /// The sensor manager interface. This is responsible for managing the sensors and their configurations.
        /// </summary>
        private readonly ISensorManager sensorManager;

        /// <summary>
        /// The power supply interface. This is responsible for managing power supply operations and events.
        /// </summary>
        private readonly IPowerSupply powerSupply;

        /// <summary>
        /// Flag to ignore measurement events. This is used to prevent updates when toggling logging, deleting plots, etc.
        /// </summary>
        private volatile bool ignoreMeasurementEvents = false;

        /// <summary>
        /// This is used to prevent re-entrancy issues when toggling logging.
        /// </summary>
        private bool isTogglingLogging = false;

        private bool stopLoggingAfterSequence = false;

        /// <summary>
        /// Represents the unique identifier for the current session.
        /// </summary>
        /// <remarks>This field is initialized to <see cref="Guid.Empty"/> by default and can be used to
        /// track or identify a specific session.</remarks>
        private Guid sessionGuid = Guid.Empty;

        /// <summary>
        /// Initializes a new instance of the <see cref="MainPresenter"/> class, which acts as the central coordinator
        /// for managing interactions between the view, plot manager, logger, communication coordinator, sensor
        /// manager, and power supply.
        /// </summary>
        /// <remarks>This constructor wires up event handlers to facilitate communication between the
        /// provided components. It also initializes the view by calling its <see cref="IMainView.InitForm"/>
        /// method.</remarks>
        /// <param name="view">The view interface that provides user interaction and UI event handling.</param>
        /// <param name="plotManager">The plot manager responsible for handling plotting-related operations.</param>
        /// <param name="logger">The logger used for logging application events and messages.</param>
        /// <param name="communication">The communication coordinator responsible for managing communication-related events and data parsing.</param>
        /// <param name="sensorManager">The sensor manager responsible for managing sensor-related operations and configurations.</param>
        /// <param name="powerSupply">The power supply model responsible for managing power supply operations.</param>
        public MainPresenter (IMainView view, IPlotManager plotManager, ILogger logger, ICommunicationCoordinator coordinator, ISensorManager sensorManager, IPowerSupply powerSupply)
        {
            this.view = view;
            this.plotManager = plotManager;
            this.logg = logger;
            this.sensorManager = sensorManager;
            this.powerSupply = powerSupply;
            this.comCoor = coordinator;

            //From View
            this.view.SerialCommandIssued += View_SerialCommandIssued;
            this.view.SensorCommandIssued += View_SensorCommandIssued;
            this.view.LogCommandIssued += View_LogCommandIssued;
            this.view.PowerSupplyCommandIssued += View_PowerSupplyCommandIssued;
            this.view.OnPlotEvent += View_OnPlotEvent;

            //From CommunicationCoordinator
            this.comCoor.OnDataParsed += ComCoor_OnDataParsed;
            this.comCoor.OnSensorsChanged += ComCoor_OnSensorsChanged;
            this.comCoor.OnOpenPortsChanged += ComCoor_OpenPortsChanged;
            this.comCoor.OnBufferUpdated += ComCoor_OnBufferUpdated;

            //From SensorManager
            this.sensorManager.OnSensorsChanged += SensorManager_OnSensorsChanged;
            this.sensorManager.OnRemoteConfigurationChanged += SensorManager_SendCommand;
            this.sensorManager.OnMeasurementUpdated += SensorManager_OnMeasurementUpdated;
            this.sensorManager.OnSensorConfigurationChanged += (sender, args) => view.UpdateSensor(args);

            //From Logger
            this.logg.OnLoggerConfigChanged += Logger_OnLoggerConfigChanged;
            this.logg.IsLoggerBusy += Logg_IsLoggerBusy;

            //From PowerSupply
            this.powerSupply.StateChanged += PowerSupply_StateChanged;
            this.powerSupply.OperationCompleted += PowerSupply_OperationCompleted;
            this.powerSupply.ErrorOccurred += PowerSupply_ErrorOccurred;
            this.powerSupply.ChartUpdated += PowerSupply_ChartUpdated;
            this.powerSupply.ListUpdated += PowerSupply_ListUpdated;
            this.powerSupply.TimerLabelUpdated += PowerSupply_TimerLabelUpdated;
            this.powerSupply.ProfileLoaded += PowerSupply_ProfileLoaded;

            //Initialize the view
            view.InitForm();

            //Set the visibility of the Debug notice of the Power Supply in the view
            view.SetControlVisible(MainViewControl.lblDebug, powerSupply is MatsusadaPowerSupplyMock);
        }

        private void Logg_IsLoggerBusy (object sender, bool e)
        {
            view.UpdateLoggerBusy(e);
        }

        /// <summary>
        /// Handles plot-related events triggered by the view.
        /// </summary>
        /// <remarks>This method processes plot events based on their type: <list type="bullet"> <item>
        /// <description><see cref="PlotEventType.Create"/>: Adds a new plot for the specified sensor, including
        /// subplots and axis labels.</description> </item> <item> <description><see cref="PlotEventType.Remove"/>:
        /// Removes an existing plot for the specified sensor and temporarily suppresses measurement events during the
        /// operation.</description> </item> <item> <description><see cref="PlotEventType.Edit"/>: Updates the title of
        /// an existing plot for the specified sensor.</description> </item> </list> Throws an <see
        /// cref="ArgumentOutOfRangeException"/> if the event type is not recognized.</remarks>
        /// <param name="sender">The source of the event, typically the view.</param>
        /// <param name="e">The event data containing details about the plot operation, such as the event type, sensor ID, and plot
        /// information.</param>
        /// <exception cref="ArgumentOutOfRangeException">Thrown if the event type specified in <paramref name="e"/> is not valid.</exception>
        private void View_OnPlotEvent (object sender, PlotEventArgs e)
        {
            switch (e.EventType)
            {
                case PlotEventType.Create:
                    var labels = e.Plots.Keys.ToList();
                    var yLabels = new Dictionary<string, string>();
                    foreach (var label in labels)
                    {
                        yLabels.Add(label, label); // Default case, use the label as is
                    }
                    var subPlots = new Dictionary<string, Control>();
                    foreach (var kvp in e.Plots)
                    {
                        if (kvp.Key != "main")
                            subPlots.Add(kvp.Key, kvp.Value);
                    }

                    plotManager.AddPlot(e.PlotId, e.Plots["main"], subPlots, yLabels);
                    break;
                case PlotEventType.Remove:
                    ignoreMeasurementEvents = true; // Start ignoring events
                    plotManager.RemovePlot(e.PlotId);
                    ignoreMeasurementEvents = false; // Resume event handling
                    break;
                case PlotEventType.Edit:
                    plotManager.UpdatePlotTitle(e.PlotId, e.PlotName);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void ComCoor_OnBufferUpdated (object sender, BufferUpdatedEventArgs e)
        {
            view.UpdateBuffers(e.ComBufferValues);
        }

        private void ComCoor_OpenPortsChanged (object sender, string[] e)
        {
            view.UpdateSerialConnections(e);
        }

        private void ComCoor_OnSensorsChanged (object sender, SensorConfigChangedEventArgs e)
        {
            sensorManager.UpdateSensorList(e.SensorIdToMeasurementCountMap);
        }

        private void SensorManager_OnSensorsChanged (object sender, SensorsChangedEventArgs e)
        {
            view.UpdateSensors(e.Sensors);

        }

        /// <summary>
        /// Handles measurement update events from the sensor manager and updates the plot, averages, and logging.
        /// </summary>
        /// <param name="sender">The event sender (sensor manager).</param>
        /// <param name="e">The event arguments containing the sensor ID and measurement data.</param>
        private void SensorManager_OnMeasurementUpdated (object sender, KeyAndMeasurementEventArgs e)
        {
            if (ignoreMeasurementEvents) // Ignore events when toggling logging
                return;

            if (sessionGuid != Guid.Empty && sessionGuid != e.Measurements.SessionGuid)
            {
                return; // Ignore events from other sessions
            }

            var logData = e.Measurements.LogData;
            // Log new data if session matches
            if (sessionGuid != Guid.Empty && sessionGuid == e.Measurements.SessionGuid)
            {
                if (logData.Time != null)
                {
                    logg.LogDataToCSV(logData.Time, logData.Current, logData.Voltage, e.Measurements.SensorName);
                }
            }

            var plotData = e.Measurements.PlotData;
            double averagesLineWidth = 4; // Width of the average line in pixels
            ScottPlot.Color? currentColor = null;
            ScottPlot.Color? voltageColor = null;
            double invalidColorChangePercentage = 1.0;

            if (e.Measurements.InvalidCurrentPercentage > invalidColorChangePercentage)
                currentColor = ScottPlot.Color.FromSDColor(System.Drawing.Color.Red);
            if (e.Measurements.PlotData.Voltage != null && e.Measurements.InvalidVoltagePercentage > invalidColorChangePercentage)
                voltageColor = ScottPlot.Color.FromSDColor(System.Drawing.Color.Red);

            if (view.IsPlottingEnabled)
            {
                // Plot current
                if (logData.Current != null)
                    plotManager.UpdateSeries(e.SensorId, PlotIDMapper.SubPlotIds[MeasurementType.Current], plotData.Time, plotData.Current, color: currentColor);

                // Plot voltage if available
                if (logData.Voltage != null)
                    plotManager.UpdateSeries(e.SensorId, PlotIDMapper.SubPlotIds[MeasurementType.Voltage], plotData.Time, plotData.Voltage, color: voltageColor);

                // Plot current average as a single point
                if (logData.Current != null && logData.Time != null && logData.Time.Length > 0)
                    plotManager.UpdateSeries(
                        e.SensorId,
                        PlotIDMapper.SubPlotIds[MeasurementType.Current],
                        new double[] { logData.Time[logData.Time.Length - 1] },
                        new double[] { e.Measurements.AverageCurrent },
                        PlotIDMapper.SignalIds[MeasurementType.Current][PlotType.Average],
                        PlottableType.DataLogger,
                        true, // Bring to front
                        averagesLineWidth
                    );

                // Plot voltage average as a single point if available
                if (logData.Voltage != null && logData.Time != null && logData.Time.Length > 0)
                    plotManager.UpdateSeries(
                        e.SensorId,
                        PlotIDMapper.SubPlotIds[MeasurementType.Voltage],
                        new double[] { logData.Time[logData.Time.Length - 1] },
                        new double[] { e.Measurements.AverageVoltage },
                        PlotIDMapper.SignalIds[MeasurementType.Voltage][PlotType.Average],
                        PlottableType.DataLogger,
                        true, // Bring to front
                        averagesLineWidth
                    );

                var currentLimits = e.Measurements.CurrentLimits;
                var voltageLimits = e.Measurements.VoltageLimits;
                double limitLineWidth = 5; // Width of the limit lines in pixels

                // Set current limits to plot
                if (currentLimits != null && currentLimits.Length == 2 && logData.Current != null && logData.Current.Length > 0)
                {
                    plotManager.SetAxisLinesToPlot(
                    e.SensorId,
                    PlotIDMapper.SubPlotIds[MeasurementType.Current],
                    currentLimits,
                    ScottPlot.Color.FromSDColor(System.Drawing.Color.Red),
                    limitLineWidth
                                                                                                                                      );
                }

                if (voltageLimits != null && voltageLimits.Length == 2 && logData.Voltage != null && logData.Voltage.Length > 0)
                {
                    // Set voltage limits to plot
                    plotManager.SetAxisLinesToPlot(
                    e.SensorId,
                    PlotIDMapper.SubPlotIds[MeasurementType.Voltage],
                    voltageLimits,
                    ScottPlot.Color.FromSDColor(System.Drawing.Color.Red),
                    limitLineWidth
                );
                }
            }

            // Format and show averages
            var cValue = e.Measurements.AverageCurrent;
            string cUnit = "A";
            DataUtils.FormatMeasurementValue(ref cValue, ref cUnit);

            var vValue = e.Measurements.AverageVoltage;
            string vUnit = "V";
            if (logData.Voltage != null)
                DataUtils.FormatMeasurementValue(ref vValue, ref vUnit);

            view.ShowAverages(e.SensorId, cValue, cUnit, vValue, vUnit);
            view.ShowInvalidDataPercentage(e.SensorId, e.Measurements.InvalidCurrentPercentage, e.Measurements.InvalidVoltagePercentage);
            view.ShowTimeDeviation(e.SensorId, e.Measurements.TimeDeviation, e.Measurements.TimeDeviationPercentage);
        }

        private void ComCoor_OnDataParsed (object sender, DataParsedEventArgs e)
        {
            if (e.Data.NumberOfMeasurements > 0 && e.Data.Measurements[0].Length > 1)
            {
                view.UpdateParsedSampleCount(e.Data.Measurements[0].Length);

                //var sw = Stopwatch.StartNew();
                if (e.Data.NumberOfMeasurements > 1)
                {
                    sensorManager.AddMeasurements(
                        e.SensorId,
                        e.Data.Measurements[0].Span,
                        e.Data.Measurements[1].Span,
                        e.Data.SessionGuid,
                        e.Data.SampleCounterStart,
                        e.Data.SampleRateHz);

                    // Update the sensor status when a change occurs in the sensor
                    switch (e.Data.StatusArgs.StatusChange)
                    {
                        case Status.Gain:
                            sensorManager.UpdateSensorStatus(e.SensorId, sessionGuid, pgaGain: e.Data.StatusArgs.StatusValue);
                            break;
                        case Status.Frequency:
                            Console.WriteLine($"New frequency: {e.Data.StatusArgs.StatusValue}");
                            sensorManager.UpdateSensorStatus(e.SensorId, sessionGuid, frequency: e.Data.StatusArgs.StatusValue);

                            break;
                        case Status.None:
                            // No status change to update
                            break;
                        case Status.Sync:
                            sensorManager.UpdateSensorStatus(e.SensorId, sessionGuid, sync: true);
                            break;
                        default:
                            throw new ArgumentOutOfRangeException();
                    }
                }
                //sw.Stop();
                ////Console.WriteLine($"Sensor ID: {e.SensorId}");
                ////Console.WriteLine($"Number of samples: {e.Data.Measurements[0].Length}");
                //Console.WriteLine($"AddMeasurements took {sw.ElapsedMilliseconds} ms");
            }
        }

        private void Logger_OnLoggerConfigChanged (object sender, LoggerConfigChangedEventArgs e)
        {
            view.UpdateLogElements(e.Path, e.LoggingEnabled);
        }

        private void View_LogCommandIssued (object sender, LogCommandEventArgs e)
        {
            switch (e.Command)
            {
                case LogCommandType.LoadFile:
                    throw new NotImplementedException("Load file functionality has been removed.");
                case LogCommandType.ToggleLogging:
                    if (isTogglingLogging)
                        return; // Prevent re-entrancy
                    toggleLogging();
                    break;
                case LogCommandType.PathChanged:
                    logg.SetSelectedDirectoryAndBaseName(e.Path);
                    break;
                case LogCommandType.UpdateBaseName:
                    logg.SetBaseName(e.Path);
                    break;
                case LogCommandType.AutomaticFileNumbering:
                    logg.SetAutoFileNumbering(e.AutomaticFileNumbering);
                    break;
                case LogCommandType.LogInFolder:
                    logg.SetLogFilesInFolder(e.LogInFolder);
                    break;
                case LogCommandType.LogFileFormatChanged:
                    logg.SetLogFileFormat(e.LogFileFormat);
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void toggleLogging ()
        {
            isTogglingLogging = true;
            try
            {
                if (!logg.IsLoggingEnabled)
                {
                    ignoreMeasurementEvents = true;
                    if (!sensorManager.AllSensorsNulled())
                    {
                        if (view.ShowMessageBoxAndGetResult("One or more sensors are not nulled. Do you still want to start logging?") == false)
                        {
                            ignoreMeasurementEvents = false; // Resume event handling
                            isTogglingLogging = false; // Reset the flag
                            return; // User chose not to proceed with logging if sensors are not nulled
                        }
                    }
                    sessionGuid = Guid.NewGuid();
                    logg.ToggleLogging();
                    //plotManager.ClearSeries(); // Clear all plots
                    sensorManager.DisableSensors();
                    ignoreMeasurementEvents = false;
                    ResetAllSensorsAsync(sessionGuid); // Use async reset
                    comCoor.UpdateAllSessionGuids(sessionGuid);
                    comCoor.SyncAllSensors(sessionGuid);
                }
                else
                {
                    sessionGuid = Guid.Empty;
                    sensorManager.SetAllSensorsSessionGuid(sessionGuid);
                    comCoor.UpdateAllSessionGuids(sessionGuid);
                    logg.ToggleLogging();
                }
            }
            finally
            {
                ignoreMeasurementEvents = false;
                isTogglingLogging = false;
            }
        }

        private void View_SensorCommandIssued (object sender, SensorCommandEventArgs e)
        {
            switch (e.Command)
            {
                case SensorCommandType.UpdateSensorConfiguration:
                    sensorManager.ApplyConfiguration(e.Config);
                    break;
                case SensorCommandType.ResetAllMeasurements:
                    try
                    {
                        sessionGuid = Guid.Empty;
                        comCoor.UpdateAllSessionGuids(sessionGuid);
                        sensorManager.DisableSensors();
                        ignoreMeasurementEvents = false; // Ensure event handling is always resumed
                        ResetAllSensorsAsync(sessionGuid); // Use async reset
                    }
                    finally
                    {
                        ignoreMeasurementEvents = false; // Ensure event handling is always resumed
                    }
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void View_SerialCommandIssued (object sender, SerialCommandEventArgs e)
        {
            switch (e.Command)
            {
                case SerialCommandType.RefreshPorts:
                    view.UpdatePortNames(comCoor.GetAvailablePorts());
                    break;
                case SerialCommandType.Connect:
                    comCoor.Open(e.PortName, e.BaudRate);
                    break;
                case SerialCommandType.Disconnect:
                    comCoor.Close(e.PortName);
                    break;
                case SerialCommandType.StartMeasurement:
                    if (e.SamplingRate > 0)
                    {
                        string samplingRateCommand = CommandParser.GetSFCommand(e.SamplingRate);
                        comCoor.SendData(e.PortName, samplingRateCommand);
                    }

                    comCoor.SendData(e.PortName, "y");
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        private void SensorManager_SendCommand (object sender, RemoteConfigurationChangedEventArgs e)
        {
            if (e.SensorId == null)
            {
                throw new ArgumentNullException(nameof(e.SensorId), "Sensor ID cannot be null.");
            }
            string command = string.Empty;
            if (e.PgaConfigChanged)
            {
                command = CommandParser.GetPGACommand(e.NewPgaMode, (int)e.NewPgaGain);
            }
            else if (e.SamplingRateChanged)
            {
                //command = CommandParser.GetADCCommand(e.NewAdcResolution, e.NewOSR);
                command = CommandParser.GetSFCommand((int)e.NewSamplingRate); // Ensure this method is implemented correctly
            }
            comCoor.SendData(e.SensorId, command);

            if (e.SamplingRateChanged)
                sensorManager.UpdateSensorStatus(e.SensorId, sessionGuid, frequency: (int)e.NewSamplingRate);
            if (e.PgaConfigChanged)
                sensorManager.UpdateSensorStatus(e.SensorId, sessionGuid, pgaGain: (int)e.NewPgaGain);
        }

        /// <summary>
        /// Resets all sensors asynchronously and updates the UI after reset.
        /// Ensures exceptions are handled and UI updates are marshaled to the UI thread.
        /// </summary>
        /// <param name="sessionGuid">The session GUID for the reset operation.</param>
        private async void ResetAllSensorsAsync (Guid sessionGuid)
        {
            try
            {
                await System.Threading.Tasks.Task.Run(() =>
                {
                    try
                    {
                        sensorManager.ResetSensors(sessionGuid);
                    }
                    catch (Exception ex)
                    {
                        // Log or handle background exceptions as needed
                        // Optionally marshal to UI thread for user notification
                        System.Diagnostics.Debug.WriteLine("Exception in ResetSensors: " + ex);
                    }
                });
            }
            catch (Exception ex)
            {
                // Handle exceptions from Task.Run or continuation
                System.Diagnostics.Debug.WriteLine("Exception in ResetAllSensorsAsync: " + ex);
                // Optionally marshal to UI thread for user notification
            }
        }

        private void PowerSupply_StateChanged (object sender, StateChangedEventArgs e)
        {
            bool isConnected = e.IsConnected;
            bool isRemoteEnabled = e.IsRemoteEnabled && isConnected;
            bool isSequenceLoaded = e.IsSequenceLoaded && isRemoteEnabled;
            bool isSequenceRunning = isSequenceLoaded && e.IsSequenceRunning;

            // Update the view depending on the connected status of the power supply
            view.SetControlEnabled(MainViewControl.BtnRemote, isConnected && !isSequenceRunning);
            view.SetControlEnabled(MainViewControl.BtnDisable, isConnected);
            view.SetControlEnabled(MainViewControl.BtnClear, isConnected && !isSequenceRunning);
            view.SetControlEnabled(MainViewControl.DataGridView, isConnected);
            view.SetControlEnabled(MainViewControl.CbStartLoggingWithSequence, isConnected);
            view.SetControlEnabled(MainViewControl.CbStopLoggingWithSequence, isConnected);

            // Update the view depending on the remote control status of the power supply
            System.Drawing.Color remoteButtonColor;
            if (!isConnected)
                remoteButtonColor = System.Drawing.Color.Gray;
            else if (isRemoteEnabled)
                remoteButtonColor = System.Drawing.Color.Green;
            else
                remoteButtonColor = System.Drawing.Color.Red;

            view.SetButtonBackColor(MainViewControl.BtnRemote, remoteButtonColor);
            view.SetControlEnabled(MainViewControl.NumericUpDown1, isRemoteEnabled && !isSequenceRunning);
            view.SetControlEnabled(MainViewControl.BtnLoad, isRemoteEnabled && !isSequenceRunning);

            // Update the view depending on the sequence loaded status of the power supply
            view.SetControlEnabled(MainViewControl.BtnStart, isSequenceLoaded);

            // Update the view depending on the sequence running status of the power supply, also handle logging state
            if (isSequenceRunning)
            {
                view.SetButtonText(MainViewControl.BtnStart, "Stop");
            }
            else
            {
                if (stopLoggingAfterSequence && logg.IsLoggingEnabled) // Stop logging if the flag is set
                {
                    toggleLogging(); // This will handle toggling logging off
                }
                view.SetButtonText(MainViewControl.BtnStart, "Start");
            }
        }

        /// <summary>
        /// Handles power supply commands from the view and forwards them to the model.
        /// </summary>
        private async void View_PowerSupplyCommandIssued (object sender, PowerSupplyCommandEventArgs e)
        {
            switch (e.Command)
            {
                case PowerSupplyCommandType.Open:
                    try
                    {
                        powerSupply.Open();
                    }
                    catch (Exception ex)
                    {
                        view.ShowError($"Failed to open power supply: Are you sure the Powersupply is plugged in?");
                        return; // Exit if opening fails
                    }
                    break;
                case PowerSupplyCommandType.Close:
                    if (powerSupply.IsRemoteEnabled)
                        powerSupply.DisableRemote(); // Ensure remote control is disabled before closing
                    if (powerSupply.IsConnected)
                        powerSupply.Close();
                    break;
                case PowerSupplyCommandType.RemoteInit:
                    await powerSupply.EnableRemote();
                    break;
                case PowerSupplyCommandType.DisableRemote:
                    powerSupply.DisableRemote();
                    break;
                case PowerSupplyCommandType.LoadProfile:
                    powerSupply.LoadProfile(e.FilePath);
                    break;
                case PowerSupplyCommandType.StartSequence:
                    stopLoggingAfterSequence = e.StopLoggingAfterSequence;
                    if (e.StartLogging)
                    {
                        if (!logg.IsLoggingEnabled)
                        {
                            if (!isTogglingLogging) // Prevent re-entrancy issues when toggling logging
                                toggleLogging();
                        }

                        if (!logg.IsLoggingEnabled) // Logging could not be started
                            if (view.ShowMessageBoxAndGetResult("Do you want to start the sequence without logging?") == false)
                                break; // User chose not to start the sequence without logging

                        powerSupply.StartSequence();
                    }
                    else
                    {
                        powerSupply.StartSequence();
                    }
                    break;
                case PowerSupplyCommandType.StopSequence:
                    stopLoggingAfterSequence = e.StopLoggingAfterSequence;
                    powerSupply.StopSequence();
                    break;
                case PowerSupplyCommandType.SetAutoDisableLogging:
                    stopLoggingAfterSequence = e.StopLoggingAfterSequence;
                    break;
                case PowerSupplyCommandType.SetVoltage:
                    powerSupply.SendVoltage(e.Voltage);
                    break;
                case PowerSupplyCommandType.Write:
                    // If you want to support direct write, you may need to expose a method in the model
                    // Example: powerSupply.WriteCommand(e.CommandString);
                    break;
                case PowerSupplyCommandType.Read:
                    if (powerSupply is MatsusadaPowerSupply realRead)
                    {
                        string result = "";
                        realRead.USB_Read(ref result);
                        // Optionally, update the view with the result
                    }
                    break;
                case PowerSupplyCommandType.Clear:
                    plotManager.ClearSeries(MeasurementType.PowerSupply.ToString());
                    break;
            }
        }

        /// <summary>
        /// Handles operation completion events from the power supply.
        /// </summary>
        private void PowerSupply_OperationCompleted (object sender, OperationCompletedEventArgs e)
        {
            // Show status in the UI
            view.ShowStatus($"{e.Operation.ToString()}: {(e.Success ? "OK" : "Failed")}", e.Message);
        }

        /// <summary>
        /// Handles error events from the power supply.
        /// </summary>
        private void PowerSupply_ErrorOccurred (object sender, ErrorEventArgs e)
        {
            view.ShowError(e.Exception.Message);
        }

        /// <summary>
        /// Handles chart update events from the power supply.
        /// </summary>
        private void PowerSupply_ChartUpdated (object sender, ChartUpdateEventArgs e)
        {
            //view.AddChartPoint(e.ElapsedTime, e.Voltage);
            plotManager.UpdateSeries(MeasurementType.PowerSupply.ToString(), PlotIDMapper.SubPlotIds[MeasurementType.PowerSupply], new double[] { e.ElapsedTime / 1000 }, new double[] { e.Voltage * 1000 }, PlotIDMapper.SignalIds[MeasurementType.PowerSupply][PlotType.Default], PlottableType.DataLogger, true, 2);
            view.UpdateElapsedTimeLabel(e.ElapsedTime);
        }

        /// <summary>
        /// Handles list update events from the power supply.
        /// </summary>
        private void PowerSupply_ListUpdated (object sender, ListUpdateEventArgs e)
        {
            view.AddListEntry(e.Entry);
        }

        /// <summary>
        /// Handles timer label update events from the power supply.
        /// </summary>
        private void PowerSupply_TimerLabelUpdated (object sender, TimerLabelUpdateEventArgs e)
        {
            view.UpdateTimerLabel(e.Elapsed, e.State);
        }

        /// <summary>
        /// Handles the ProfileLoaded event from the power supply and updates the data grid in the view.
        /// </summary>
        private void PowerSupply_ProfileLoaded (object sender, ProfileLoadedEventArgs e)
        {
            view.UpdateDataGrid(e.Profile);
        }
    }
}
