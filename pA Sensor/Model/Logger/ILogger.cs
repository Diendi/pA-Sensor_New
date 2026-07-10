using System;

namespace pA_Sensor.Model.Logger
{
    public enum LogFileFormat
    {
        Csv,
        Binary
    }

    /// <summary>
    /// Interface for logging functionality, including file/folder management and logging configuration.
    /// Supports both file-based and folder-based logging modes.
    /// </summary>
    public interface ILogger
    {
        /// <summary>
        /// Gets the current logging enabled status.
        /// </summary>
        bool IsLoggingEnabled { get; }

        /// <summary>
        /// Event triggered when the logger configuration changes, such as the file/folder path or logging status.
        /// </summary>
        event EventHandler<LoggerConfigChangedEventArgs> OnLoggerConfigChanged;

        /// <summary>
        /// Event triggered when the Backgroundworker starts/stops working.
        /// </summary>
        event EventHandler<bool> IsLoggerBusy;

        /// <summary>
        /// Gets the current directory where logs are stored.
        /// </summary>
        /// <returns>The current directory path as a string.</returns>
        string GetCurrentDirectory ();

        /// <summary>
        /// Gets the current file name (with extension) or folder name used for logging, depending on mode.
        /// </summary>
        /// <returns>The current file name or folder name as a string.</returns>
        string GetCurrentFileName ();

        /// <summary>
        /// Gets the full file or folder path of the current log target.
        /// </summary>
        /// <returns>The full file or folder path as a string.</returns>
        string GetCurrentFilePath ();

        /// <summary>
        /// Loads data from a CSV file and extracts time, current, and voltage values into separate arrays.
        /// </summary>
        /// <param name="filePath">The path to the CSV file.</param>
        /// <param name="tValues">Output array of time values.</param>
        /// <param name="cValues">Output array of current values.</param>
        /// <param name="vValues">Output array of voltage values.</param>
        void LoadDataFromFile (string filePath, out double[] tValues, out double[] cValues, out double[] vValues);

        /// <summary>
        /// Logs measurement data. If folder mode is enabled, logs to a per-sensor file in a subfolder.
        /// </summary>
        /// <param name="timeArray">Array of time values.</param>
        /// <param name="currentArray">Array of current values.</param>
        /// <param name="voltageArray">Array of voltage values.</param>
        /// <param name="sensorName">Optional sensor name for per-sensor logging. Required if folder mode is enabled.</param>
        void LogDataToCSV (double[] timeArray, double[] currentArray, double[] voltageArray, string sensorName = null);

        /// <summary>
        /// Sets the file format used for new log data.
        /// </summary>
        /// <param name="format">The desired log file format.</param>
        void SetLogFileFormat (LogFileFormat format);

        /// <summary>
        /// Enables or disables automatic file/folder numbering for log files or folders.
        /// </summary>
        /// <param name="isAutoFileNumEnabled">True to enable automatic numbering, false to disable.</param>
        void SetAutoFileNumbering (bool isAutoFileNumEnabled);

        /// <summary>
        /// Sets the base name for log files or folders (without extension).
        /// </summary>
        /// <param name="baseName">The base name as a string.</param>
        void SetBaseName (string baseName);

        /// <summary>
        /// Sets the directory and base name for the log file or folder.
        /// </summary>
        /// <param name="selectedDirectory">The directory where the log file or folder will be stored.</param>
        /// <param name="baseName">The base name for the log file or folder.</param>
        void SetDirectoryAndBaseName (string selectedDirectory, string baseName);

        /// <summary>
        /// Sets the directory where log files or folders will be stored.
        /// </summary>
        /// <param name="selectedDirectory">The directory path as a string.</param>
        void SetSelectedDirectory (string selectedDirectory);

        /// <summary>
        /// Sets the full path (directory and base name) for the log file or folder.
        /// </summary>
        /// <param name="selectedFullPath">The full path of the log file or folder as a string.</param>
        void SetSelectedDirectoryAndBaseName (string selectedFullPath);

        /// <summary>
        /// Toggles the logging state between enabled and disabled.
        /// </summary>
        /// <returns>True if logging is enabled after the toggle, false otherwise.</returns>
        bool ToggleLogging ();

        /// <summary>
        /// Sets the logging status to enabled or disabled.
        /// </summary>
        /// <param name="enabled">True to enable logging, false to disable.</param>
        void SetLoggingEnabled (bool enabled);

        /// <summary>
        /// Enables or disables logging files in a folder per sensor.
        /// </summary>
        /// <param name="enabled">True to enable folder-per-sensor logging, false to disable (file mode).</param>
        void SetLogFilesInFolder (bool enabled);
    }

    /// <summary>
    /// Event arguments for the OnLoggerConfigChanged event, containing the file or folder path and logging status.
    /// </summary>
    public class LoggerConfigChangedEventArgs : EventArgs
    {
        /// <summary>
        /// Gets the file or folder path of the log target.
        /// </summary>
        public string Path { get; }

        /// <summary>
        /// Gets a value indicating whether logging is enabled.
        /// </summary>
        public bool LoggingEnabled { get; }

        /// <summary>
        /// Initializes a new instance of the LoggerConfigChangedEventArgs class.
        /// </summary>
        /// <param name="path">The file or folder path of the log target.</param>
        /// <param name="loggingEnabled">True if logging is enabled, false otherwise.</param>
        public LoggerConfigChangedEventArgs (string path, bool loggingEnabled)
        {
            Path = path ?? throw new ArgumentNullException(nameof(path));
            LoggingEnabled = loggingEnabled;
        }
    }
}
