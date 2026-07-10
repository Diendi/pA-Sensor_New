using pA_Sensor.Presenter.ConfigurationUtils;
using pA_Sensor.Model.Logger;
using ScottPlot.WinForms;
using System;
using System.Collections.Generic;
using System.Drawing;

namespace pA_Sensor.View
{
    /// <summary>
    /// Main view interface for the application, composed of power supply, sensor, logger, and serial communication views.
    /// </summary>
    public interface IMainView : IPowerSupplyView, ISensorView, ILoggerView, ISerialCommunicationView
    {
        /// <summary>
        /// Initializes the form and sets up the necessary components.
        /// </summary>
        void InitForm ();

        /// <summary>
        /// Enables or disables a control by name.
        /// </summary>
        /// <param name="control">The control's name.</param>
        /// <param name="enabled">True to enable, false to disable.</param>
        void SetControlEnabled (MainViewControl control, bool enabled);

        /// <summary>
        /// Sets the visibility of the specified control.
        /// </summary>
        /// <param name="control">The control whose visibility is to be updated. Cannot be null.</param>
        /// <param name="visible">A value indicating whether the control should be visible.  <see langword="true"/> to make the control
        /// visible; otherwise, <see langword="false"/>.</param>
        void SetControlVisible (MainViewControl control, bool visible);

        /// <summary>
        /// Sets the background color of a button by name.
        /// </summary>
        /// <param name="button">The button's name.</param>
        /// <param name="color">The color to set.</param>
        void SetButtonBackColor (MainViewControl button, Color color);

        /// <summary>
        /// Sets the text of a button by name.
        /// </summary>
        /// <param name="button">The button's name.</param>
        /// <param name="text">The text to set.</param>
        void SetButtonText (MainViewControl button, string text);

        /// <summary>
        /// Shows an error message in the UI.
        /// </summary>
        /// <param name="message">The error message.</param>
        void ShowError (string message);

        /// <summary>
        /// Shows a message box and returns the result.
        /// </summary>
        /// <param name="message">The message to display.</param>
        /// <returns>True if the user confirms, otherwise false.</returns>
        bool ShowMessageBoxAndGetResult (string message);

        bool IsPlottingEnabled { get; }
    }

    /// <summary>
    /// Power supply related view functionality.
    /// </summary>
    public interface IPowerSupplyView
    {
        /// <summary>
        /// Event triggered when a power supply command is issued.
        /// </summary>
        event EventHandler<PowerSupplyCommandEventArgs> PowerSupplyCommandIssued;

        /// <summary>
        /// Updates a status message in the UI.
        /// </summary>
        /// <param name="status">The status type.</param>
        /// <param name="message">The status message.</param>
        void ShowStatus (string status, string message);

        /// <summary>
        /// Adds a new entry to the voltage/time list.
        /// </summary>
        /// <param name="entry">The string to add to the list.</param>
        void AddListEntry (string entry);

        /// <summary>
        /// Clears the voltage/time list.
        /// </summary>
        void ClearList ();

        /// <summary>
        /// Updates the timer label and its color.
        /// </summary>
        /// <param name="elapsed">Elapsed time.</param>
        /// <param name="state">"Hold" or "Ramp".</param>
        void UpdateTimerLabel (TimeSpan elapsed, string state);

        /// <summary>
        /// Updates the elapsed time label.
        /// </summary>
        /// <param name="elapsedTime">Elapsed time in ms.</param>
        void UpdateElapsedTimeLabel (double elapsedTime);

        /// <summary>
        /// Updates the data grid with the loaded profile.
        /// </summary>
        /// <param name="profile">List of (voltage, duration, rampspeed) tuples.</param>
        void UpdateDataGrid (IList<(double Voltage, double Duration, double Rampspeed)> profile);
    }

    /// <summary>
    /// Sensor related view functionality.
    /// </summary>
    public interface ISensorView
    {
        /// <summary>
        /// Event triggered when the sensor configuration is changed.
        /// This can be used to update the configuration of the sensors.
        /// </summary>
        event EventHandler<SensorCommandEventArgs> SensorCommandIssued;

        /// <summary>
        /// Updates the visual elements related to sensor configuration.
        /// </summary>
        /// <param name="dto">The Data Transfer Object (DTO) containing the sensor configuration.</param>
        void UpdateSensor (UserInputDTO dto);

        /// <summary>
        /// Updates existing sensors in the GUI.
        /// </summary>
        /// <param name="sensors">Dictionary of sensor IDs to UserInputDTOs.</param>
        void UpdateSensors (Dictionary<string, UserInputDTO> sensors);

        /// <summary>
        /// Event triggered when a plot action is performed in the GUI.
        /// This includes creation, removal, or modification of sensor plots.
        /// </summary>
        event EventHandler<PlotEventArgs> OnPlotEvent;

        /// <summary>
        /// Shows average values, used for zeroing the sensor.
        /// </summary>
        /// <param name="sensorId">The sensor identifier.</param>
        /// <param name="averageCurrent">The average current value.</param>
        /// <param name="currentUnit">The current unit.</param>
        /// <param name="averageVoltage">The average voltage value.</param>
        /// <param name="voltageUnit">The voltage unit.</param>
        void ShowAverages (string sensorId, double averageCurrent, string currentUnit, double averageVoltage, string voltageUnit);

        /// <summary>
        /// Displays the percentage of invalid current and voltage data for a specified sensor.
        /// </summary>
        /// <param name="sensorId">The unique identifier of the sensor for which the data is being analyzed. Cannot be null or empty.</param>
        /// <param name="invalidCurrentPercentage">The percentage of invalid current data, represented as a double between 0 and 100.</param>
        /// <param name="invalidVoltagePercentage">The percentage of invalid voltage data, represented as a double between 0 and 100.</param>
        void ShowInvalidDataPercentage (string sensorId, double invalidCurrentPercentage, double invalidVoltagePercentage);

        /// <summary>
        /// Displays the time deviation for a specified sensor.
        /// </summary>
        /// <param name="sensorId">The unique identifier of the sensor. Cannot be null or empty.</param>
        /// <param name="timeDeviation">The deviation in time, measured in seconds. Must be a non-negative value.</param>
        /// <param name="timeDeviationPercentage">The percentage of time deviation relative to the expected measurement duration.
        void ShowTimeDeviation (string sensorId, double timeDeviation, double timeDeviationPercentage);
    }

    /// <summary>
    /// Logger related view functionality.
    /// </summary>
    public interface ILoggerView
    {
        /// <summary>
        /// Event triggered when user input regarding logging is issued.
        /// This can be used to change the path, toggle logging, or load a file.
        /// </summary>
        event EventHandler<LogCommandEventArgs> LogCommandIssued;

        /// <summary>
        /// Updates the visual elements related to logging.
        /// </summary>
        /// <param name="path">The file path for logging.</param>
        /// <param name="loggingEnabled">Indicates whether logging is enabled or disabled.</param>
        void UpdateLogElements (string path, bool loggingEnabled);

        /// <summary>
        /// This is used to prevent closing the window if the logger backgroundworker is still processing data
        /// </summary>
        /// <param name="loggerBusy"></param>
        void UpdateLoggerBusy (bool loggerBusy);
    }

    /// <summary>
    /// Serial communication related view functionality.
    /// </summary>
    public interface ISerialCommunicationView
    {
        /// <summary>
        /// Event triggered when user input regarding serial communication is issued.
        /// This can be used to refresh ports or connect to a specific port.
        /// </summary>
        event EventHandler<SerialCommandEventArgs> SerialCommandIssued;

        /// <summary>
        /// Updates the available port names for serial communication.
        /// </summary>
        /// <param name="portNames">Array of available port names.</param>
        void UpdatePortNames (string[] portNames);

        /// <summary>
        /// Updates the connected ports in the GUI.
        /// </summary>
        /// <param name="connectedPorts">Array of connected port names.</param>
        void UpdateSerialConnections (string[] connectedPorts);

        /// <summary>
        /// Updates the buffer values in the GUI.
        /// </summary>
        /// <param name="comBufferValues">Dictionary mapping port names to tuples containing the current and maximum buffer values.</param>
        void UpdateBuffers (Dictionary<string, (int, int)> comBufferValues);

        /// <summary>
        /// Updates the number of parsed measurement samples received since the last UI rate update.
        /// </summary>
        /// <param name="sampleCount">Number of parsed current/voltage sample pairs.</param>
        void UpdateParsedSampleCount (int sampleCount);
    }

    public enum SerialCommandType { RefreshPorts, Connect, Disconnect, StartMeasurement }
    public enum LogCommandType { ToggleLogging, LoadFile, PathChanged, UpdateBaseName, AutomaticFileNumbering, LogInFolder, LogFileFormatChanged }
    public enum SensorCommandType { UpdateSensorConfiguration, ResetAllMeasurements }
    public enum PlotEventType { Create, Remove, Edit }

    /// <summary>
    /// Power supply command types for event-driven model control.
    /// </summary>
    public enum PowerSupplyCommandType
    {
        RemoteInit,
        DisableRemote,
        LoadProfile,
        StartSequence,
        StopSequence,
        SetAutoDisableLogging,
        SetVoltage,
        Write,
        Read,
        Clear,
        Open,
        Close
    }

    /// <summary>
    /// EventArgs for power supply commands, containing all possible parameters for each command type.
    /// Only the relevant properties for the given <see cref="Command"/> will be set.
    /// </summary>
    public class PowerSupplyCommandEventArgs : EventArgs
    {
        /// <summary>
        /// The command type to be executed.
        /// </summary>
        public PowerSupplyCommandType Command { get; }

        /// <summary>
        /// The file path for the LoadProfile command.
        /// </summary>
        public string FilePath { get; }

        /// <summary>
        /// Indicates whether to start logging with the sequence (StartSequence command).
        /// </summary>
        public bool StartLogging { get; }

        /// <summary>
        /// Indicates whether to stop logging after the sequence (StartSequence and StopSequence commands).
        /// </summary>
        public bool StopLoggingAfterSequence { get; }

        /// <summary>
        /// The voltage value for the SetVoltage command.
        /// </summary>
        public double Voltage { get; }

        /// <summary>
        /// The command string for the Write command.
        /// </summary>
        public string CommandString { get; }

        /// <summary>
        /// Initializes a new instance of the <see cref="PowerSupplyCommandEventArgs"/> class.
        /// Only set the relevant parameters for the given command.
        /// </summary>
        public PowerSupplyCommandEventArgs (
            PowerSupplyCommandType command,
            string filePath = null,
            bool startLogging = false,
            bool stopLoggingAfterSequence = false,
            double voltage = 0,
            string commandString = null)
        {
            Command = command;
            FilePath = filePath;
            StartLogging = startLogging;
            StopLoggingAfterSequence = stopLoggingAfterSequence;
            Voltage = voltage;
            CommandString = commandString;
        }
    }

    public class SerialCommandEventArgs : EventArgs
    {
        public SerialCommandType Command { get; }
        public string PortName { get; }
        public int BaudRate { get; }
        public int SamplingRate { get; }

        public SerialCommandEventArgs (SerialCommandType cmd, string port = null, int baudRate = 0, int samplingRate = 0)
        {
            Command = cmd;
            PortName = port;
            BaudRate = baudRate;
            SamplingRate = samplingRate;
        }
    }

    public class LogCommandEventArgs : EventArgs
    {
        public LogCommandType Command { get; }
        public string Path { get; }
        public bool LogInFolder { get; }
        public bool AutomaticFileNumbering { get; }
        public LogFileFormat LogFileFormat { get; }

        public LogCommandEventArgs (LogCommandType cmd, string path = null, bool logInFolder = false, bool automaticFileNumbering = false, LogFileFormat logFileFormat = LogFileFormat.Csv)
        {
            Command = cmd;
            Path = path;
            LogInFolder = logInFolder;
            AutomaticFileNumbering = automaticFileNumbering;
            LogFileFormat = logFileFormat;
        }
    }

    public class SensorCommandEventArgs : EventArgs
    {
        public SensorCommandType Command { get; }
        public UserInputDTO Config { get; }

        public SensorCommandEventArgs (SensorCommandType cmd, UserInputDTO dto = null)
        {
            Command = cmd;
            Config = dto;
        }
    }

    public class PlotEventArgs : EventArgs
    {
        public PlotEventType EventType { get; }

        public string PlotId { get; }

        public string PlotName { get; } // Only used for Created

        public Dictionary<string, FormsPlot> Plots { get; } // Only used for Created

        public string PlotType { get; } // "current" or "voltage", used for Edited or Removed

        public PlotEventArgs (PlotEventType type, string plotId, string plotName = null,
                             Dictionary<string, FormsPlot> plots = null, string plotType = null)
        {
            EventType = type;
            PlotId = plotId;
            PlotName = plotName;
            Plots = plots;
            PlotType = plotType;
        }
    }

    public enum MainViewControl
    {
        BtnRemote,
        BtnDisable,
        BtnClear,
        BtnWrite,
        BtnRead,
        TxtWrite,
        DataGridView,
        CbStartLoggingWithSequence,
        CbStopLoggingWithSequence,
        NumericUpDown1,
        BtnLoad,
        BtnStart,
        lblDebug
    }
}
