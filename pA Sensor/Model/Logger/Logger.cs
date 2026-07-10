using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace pA_Sensor.Model.Logger
{
    /// <summary>
    /// Logger implementation for logging time, current, and voltage data to CSV files.
    /// Supports automatic file numbering and optional per-sensor folder logging.
    /// Handles both file and folder naming conventions.
    /// </summary>
    internal class Logger : ILogger
    {
        // Variables for logging
        private string logPath = string.Empty; // Path to the log file or folder
        private string selectedDirectory = string.Empty; // Selected directory for the log file or folder
        private string baseName = string.Empty; // Base name for the log file or folder (no extension)
        private string fullBaseName = string.Empty; // File name for the log file (with extension)
        private int fileCnt = 0; // File counter for automatic numbering
        private bool isAutoFileNumEnabled = false; // Is automatic file numbering enabled?
        private bool isLoggingEnabled = false; // Is logging enabled?
        private bool logFilesInFolder = false; // Should log files be placed in a folder per sensor?
        private LogFileFormat logFileFormat = LogFileFormat.Csv;
        private CancellationTokenSource logCancellationTokenSource = new CancellationTokenSource(); // Cancellation token for logging tasks
        private const int MaxQueuedLogBatches = 128;
        private BlockingCollection<(double[] time, double[] current, double[] voltage, string sensor)> logQueue =
            new BlockingCollection<(double[] time, double[] current, double[] voltage, string sensor)>(MaxQueuedLogBatches); // Queue for log data to be processed
        private static readonly CultureInfo InvariantCulture = new CultureInfo("en-US");
        private volatile bool isLoggingWorkerRunning = false;
        // Cache of files that already have headers written
        private readonly HashSet<string> filesWithHeaders = new HashSet<string>();
        private readonly object filesWithHeadersLock = new object(); // Dedicated lock for filesWithHeaders

        /// <summary>
        /// Gets the current logging enabled status.
        /// </summary>
        public bool IsLoggingEnabled => isLoggingEnabled;

        /// <summary>
        /// Event triggered when logger configuration changes.
        /// </summary>
        public event EventHandler<LoggerConfigChangedEventArgs> OnLoggerConfigChanged;
        public event EventHandler<bool> IsLoggerBusy;

        /// <summary>
        /// Initializes a new instance of the Logger class with an optional selected path.
        /// </summary>
        /// <param name="selectedPath">The full path to the log file or folder (optional).</param>
        public Logger (string selectedPath = "")
        {
            SetSelectedDirectoryAndBaseName(selectedPath);
        }

        /// <summary>
        /// Initializes a new instance of the Logger class with a directory and base name.
        /// </summary>
        /// <param name="selectedDirectory">The directory for the log file or folder.</param>
        /// <param name="baseName">The base name for the log file or folder.</param>
        public Logger (string selectedDirectory, string baseName)
        {
            SetDirectoryAndBaseName(selectedDirectory, baseName);
        }

        /// <summary>
        /// Sets the selected directory and base name from a full file or folder path.
        /// </summary>
        /// <param name="selectedFullPath">The full path to the log file or folder.</param>
        public void SetSelectedDirectoryAndBaseName (string selectedFullPath)
        {
            if (string.IsNullOrEmpty(selectedFullPath))
                return;

            string newDirectory = Path.GetDirectoryName(selectedFullPath);
            string newBaseName = Path.GetFileNameWithoutExtension(selectedFullPath); // Always strips file extension
            SetDirectoryAndBaseName(newDirectory, newBaseName);
        }

        /// <summary>
        /// Sets the selected directory and base name.
        /// </summary>
        /// <param name="selectedDirectory">The directory for the log file or folder.</param>
        /// <param name="baseName">The base name for the log file or folder.</param>
        public void SetDirectoryAndBaseName (string selectedDirectory, string baseName)
        {
            SetSelectedDirectory(selectedDirectory);
            SetBaseName(baseName);
        }

        /// <summary>
        /// Sets the selected directory.
        /// </summary>
        /// <param name="selectedDirectory">The directory for the log file or folder.</param>
        public void SetSelectedDirectory (string selectedDirectory)
        {
            if (string.IsNullOrEmpty(selectedDirectory)) // Only change the directory if it is valid
            {
                if (string.IsNullOrEmpty(this.selectedDirectory)) // Show message if no directory was set and the new one is invalid
                    MessageBox.Show("Please select a valid directory.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            if (this.selectedDirectory != selectedDirectory)
            {
                this.selectedDirectory = selectedDirectory;
            }
            UpdateLogPath();
        }

        /// <summary>
        /// Sets the base name for the log file or folder.
        /// </summary>
        /// <param name="baseName">The base name for the log file or folder.</param>
        public void SetBaseName (string baseName)
        {
            if (string.IsNullOrEmpty(baseName)) // Only change the baseName if it is valid, otherwise fire event with current values
            {
                OnLoggerConfigChanged?.Invoke(this, new LoggerConfigChangedEventArgs(logPath, isLoggingEnabled));
                return;
            }
            // Always strip file extension if present
            string cleanBaseName = Path.GetFileNameWithoutExtension(baseName);

            // Only strip _X if auto-numbering is enabled, otherwise keep as is
            string newBaseName;
            int newFileCnt;
            if (isAutoFileNumEnabled)
                ParseBaseNameAndFileCnt(cleanBaseName, out newBaseName, out newFileCnt);
            else
            {
                newBaseName = cleanBaseName;
                newFileCnt = 0;
            }

            if (this.baseName != newBaseName)
            {
                this.baseName = newBaseName;
            }

            fileCnt = newFileCnt;

            UpdateLogPath();
        }

        /// <summary>
        /// Enables or disables automatic file numbering.
        /// </summary>
        /// <param name="isAutoFileNumEnabled">True to enable automatic numbering, false to disable.</param>
        public void SetAutoFileNumbering (bool isAutoFileNumEnabled)
        {
            this.isAutoFileNumEnabled = isAutoFileNumEnabled;
            // Re-parse base name to update fileCnt if needed
            string cleanBaseName = Path.GetFileNameWithoutExtension(baseName);
            string newBaseName;
            int newFileCnt;
            if (isAutoFileNumEnabled)
                ParseBaseNameAndFileCnt(cleanBaseName, out newBaseName, out newFileCnt);
            else
            {
                newBaseName = cleanBaseName;
                newFileCnt = 0;
            }
            this.baseName = newBaseName;
            fileCnt = newFileCnt;

            AdvanceFileCounterIfNeeded();
        }

        /// <summary>
        /// Enables or disables logging files in a folder per sensor.
        /// </summary>
        /// <param name="enabled">True to enable folder-per-sensor logging, false to disable.</param>
        public void SetLogFilesInFolder (bool enabled)
        {
            if (logFilesInFolder != enabled)
            {
                logFilesInFolder = enabled;

                fileCnt = 0; // Reset file counter when switching modes

                UpdateLogPath();
            }
        }

        public void SetLogFileFormat (LogFileFormat format)
        {
            if (isLoggingEnabled)
                return;

            if (logFileFormat != format)
            {
                logFileFormat = format;
                UpdateLogPath();
            }
        }

        /// <summary>
        /// Returns the current file name (with extension) or folder name, depending on mode.
        /// </summary>
        /// <returns>The current file name or folder name.</returns>
        public string GetCurrentFileName ()
        {
            return fullBaseName;
        }

        /// <summary>
        /// Returns the current directory.
        /// </summary>
        /// <returns>The current directory.</returns>
        public string GetCurrentDirectory ()
        {
            return selectedDirectory;
        }

        /// <summary>
        /// Returns the current file path (full path to file or folder).
        /// </summary>
        /// <returns>The current file path.</returns>
        public string GetCurrentFilePath ()
        {
            return logPath;
        }

        /// <summary>
        /// Starts or stops logging, and changes button text according to logging status.
        /// </summary>
        /// <returns>True if logging is enabled after the toggle, false otherwise.</returns>
        public bool ToggleLogging ()
        {
            if (!isLoggingEnabled)
            {
                if (isLoggingWorkerRunning)
                {
                    MessageBox.Show("The logger is still busy, please wait a short while.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return isLoggingEnabled;
                }

                if (!string.IsNullOrEmpty(logPath))
                {
                    // Only create files/directories when logging is started
                    InitLogFile();

                    ResetLogQueueIfNeeded();
                    isLoggingEnabled = true;

                    logCancellationTokenSource = new CancellationTokenSource();
                    StartLoggingWorker();
                }
                else
                {
                    MessageBox.Show("Please select a file and directory to log to.", "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return false;
                }
            }
            else
            {
                isLoggingEnabled = false;
                logQueue.CompleteAdding();

                AdvanceFileCounterIfNeeded();
            }
            OnLoggerConfigChanged?.Invoke(this, new LoggerConfigChangedEventArgs(logPath, isLoggingEnabled));

            return isLoggingEnabled;
        }

        private void AdvanceFileCounterIfNeeded ()
        {
            if (isAutoFileNumEnabled)
            {
                int originalFileCnt = fileCnt;
                while (true)
                {
                    string candidateName = $"{baseName}_{fileCnt}";
                    string candidatePath = GetCandidatePath(candidateName, logFilesInFolder);

                    if (logFilesInFolder)
                    {
                        if (!Directory.Exists(candidatePath))
                            break;
                    }
                    else
                    {
                        if (!File.Exists(candidatePath))
                            break;
                    }

                    fileCnt++;
                }
                // Show warning if numbers were skipped
                if (fileCnt > originalFileCnt)
                {
                    MessageBox.Show(
                        $"Some file numbers were skipped. The next available number is {fileCnt}.",
                        "Warning",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Warning
                    );
                }
                // Update the fullBaseName and logPath to reflect the skipped number
                UpdateLogPath();
            }
        }

        /// <summary>
        /// Initializes new log file or folder.
        /// </summary>
        private void InitLogFile ()
        {
            if (logFilesInFolder)
            {
                // In folder-per-sensor mode, create the folder if it does not exist
                string folderName = fullBaseName;
                string folderPath = Path.Combine(selectedDirectory, folderName);

                if (!Directory.Exists(folderPath))
                    Directory.CreateDirectory(folderPath);

                // The actual file will be created when LogDataToCSV is called with a sensorName
            }
            else
            {
                if (!Directory.Exists(selectedDirectory))
                    Directory.CreateDirectory(selectedDirectory);
                // Do NOT write header here; header will be written in the worker
            }

            if (isAutoFileNumEnabled)
            {
                fileCnt++;
            }
        }

        /// <summary>
        /// Updates the log path and file/folder name according to the current mode and settings.
        /// </summary>
        private void UpdateLogPath ()
        {
            UpdateFullBaseName();

            if (!string.IsNullOrEmpty(selectedDirectory) && !string.IsNullOrEmpty(fullBaseName))
            {
                // Path points to the file or folder depending on mode
                logPath = Path.Combine(selectedDirectory, fullBaseName);
            }
            else
            {
                logPath = string.Empty;
            }

            OnLoggerConfigChanged?.Invoke(this, new LoggerConfigChangedEventArgs(logPath, isLoggingEnabled));
        }

        /// <summary>
        /// Updates the file or folder name with automatic numbering and correct extension.
        /// </summary>
        private void UpdateFullBaseName ()
        {
            if (!string.IsNullOrEmpty(baseName))
            {
                if (isAutoFileNumEnabled)
                {
                    fullBaseName = logFilesInFolder
                        ? $"{baseName}_{fileCnt}" // Folder name, no extension
                        : $"{baseName}_{fileCnt}{GetLogFileExtension()}"; // File name with extension
                }
                else
                {
                    fullBaseName = logFilesInFolder
                        ? baseName // Folder name, no extension
                        : $"{baseName}{GetLogFileExtension()}"; // File name with extension
                }
            }
            else
            {
                if (isAutoFileNumEnabled)
                {
                    fullBaseName = logFilesInFolder
                        ? $"{fileCnt}" // Folder name, no extension
                        : $"{fileCnt}{GetLogFileExtension()}"; // File name with extension
                }
                else
                {
                    fullBaseName = logFilesInFolder
                        ? "_" // Folder name, no extension
                        : $"{baseName}{GetLogFileExtension()}"; // File name with extension
                }
            }
        }

        private string GetLogFileExtension ()
        {
            return logFileFormat == LogFileFormat.Binary ? ".pabin" : ".csv";
        }

        /// <summary>
        /// Logs data to a CSV file. If logFilesInFolder is enabled, logs to a per-sensor file in a subfolder.
        /// </summary>
        /// <param name="timeArray">Array of time values.</param>
        /// <param name="currentArray">Array of current values.</param>
        /// <param name="voltageArray">Array of voltage values.</param>
        /// <param name="sensorName">Optional sensor name for per-sensor logging. Required if logFilesInFolder is true.</param>
        public void LogDataToCSV (double[] timeArray, double[] currentArray, double[] voltageArray, string sensorName = null)
        {
            if (isLoggingEnabled)
            {
                // Enqueue the data to be logged
                logQueue.Add((timeArray, currentArray, voltageArray, sensorName));
            }
        }

        /// <summary>
        /// Loads data from a CSV file and extracts time, current, and voltage values into separate arrays.
        /// </summary>
        /// <param name="filepath">The path to the CSV file.</param>
        /// <param name="tValues">Output array of time values.</param>
        /// <param name="cValues">Output array of current values.</param>
        /// <param name="vValues">Output array of voltage values.</param>
        public void LoadDataFromFile (string filepath, out double[] tValues, out double[] cValues, out double[] vValues)
        {
            var tList = new List<double>();
            var cList = new List<double>();
            var vList = new List<double>();

            // Use buffered reading for performance
            using (var reader = new StreamReader(filepath))
            {
                // Skip timestamp and header
                reader.ReadLine(); // e.g., "2024-10-02 16:06:00.8422766"
                reader.ReadLine(); // e.g., "t (s), i (A), v (V)"

                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    // Skip empty or too-short lines
                    if (string.IsNullOrWhiteSpace(line) || line.Length < 5)
                        continue;

                    int firstComma = line.IndexOf(',');
                    if (firstComma < 0 || firstComma + 1 >= line.Length)
                        continue;

                    int secondComma = line.IndexOf(',', firstComma + 1);
                    if (secondComma < 0 || secondComma + 1 >= line.Length)
                        continue;

                    // Extract substrings using IndexOf results
                    string tStr = line.Substring(0, firstComma);
                    string iStr = line.Substring(firstComma + 1, secondComma - firstComma - 1);
                    string vStr = line.Substring(secondComma + 1);

                    // Parse using InvariantCulture for "E-notation" support
                    if (double.TryParse(tStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double t) &&
                        double.TryParse(iStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double i) &&
                        double.TryParse(vStr, NumberStyles.Float, CultureInfo.InvariantCulture, out double v))
                    {
                        tList.Add(t);
                        cList.Add(i);
                        vList.Add(v);
                    }
                }
            }

            // Convert lists to arrays for output
            tValues = tList.ToArray();
            cValues = cList.ToArray();
            vValues = vList.ToArray();
        }

        /// <summary>
        /// Sets the logging status to enabled or disabled.
        /// </summary>
        /// <param name="enabled">True to enable logging, false to disable.</param>
        public void SetLoggingEnabled (bool enabled)
        {
            if (isLoggingEnabled != enabled)
            {
                ToggleLogging();
            }
        }

        #region Helper Methods

        /// <summary>
        /// Parses a base name string and extracts the base name and file count if present.
        /// Only strips _X if auto-numbering is enabled.
        /// </summary>
        /// <param name="input">The input base name string.</param>
        /// <param name="parsedBaseName">The parsed base name (without trailing number if auto-numbering is enabled).</param>
        /// <param name="parsedFileCnt">The parsed file count, or 0 if not present.</param>
        private static void ParseBaseNameAndFileCnt (string input, out string parsedBaseName, out int parsedFileCnt)
        {
            string[] nameSplit = input.Split('_');
            int lastIndex = nameSplit.Length - 1;
            if (lastIndex >= 0 && int.TryParse(nameSplit[lastIndex], out parsedFileCnt))
            {
                parsedBaseName = string.Join("_", nameSplit, 0, lastIndex);
            }
            else
            {
                parsedBaseName = input;
                parsedFileCnt = 0;
            }
        }

        /// <summary>
        /// Constructs a candidate file or folder path for existence checking.
        /// </summary>
        /// <param name="candidateName">The candidate base name.</param>
        /// <param name="isFolder">True if checking for a folder, false for a file.</param>
        /// <returns>The full candidate path.</returns>
        private string GetCandidatePath (string candidateName, bool isFolder)
        {
            if (isFolder)
                return Path.Combine(selectedDirectory, candidateName);
            else
                return Path.Combine(selectedDirectory, $"{candidateName}{GetLogFileExtension()}");
        }

        /// <summary>
        /// Writes the CSV header to a file.
        /// </summary>
        /// <param name="path">The file path.</param>
        /// <param name="timestamp">The timestamp string.</param>
        private static void WriteCsvHeader (string path, string timestamp)
        {
            File.WriteAllText(path, "" + timestamp + "\r\nt (s), i (A), v (V)\r\n");
        }

        #endregion

        private void StartLoggingWorker ()
        {
            isLoggingWorkerRunning = true;
            IsLoggerBusy?.Invoke(this, isLoggingWorkerRunning);
            var token = logCancellationTokenSource.Token;

            // Snapshot all necessary configuration at worker start
            bool logInFolder = this.logFilesInFolder;
            LogFileFormat snapshotLogFileFormat = this.logFileFormat;
            string snapshotLogPath = this.logPath;
            string snapshotSelectedDirectory = this.selectedDirectory;
            string snapshotFullBaseName = this.fullBaseName;

            Task.Run(() =>
            {
                Thread.CurrentThread.CurrentCulture = InvariantCulture;

                // Cache for stream writers per file path
                var writerCache = new Dictionary<string, StreamWriter>();
                var binaryWriterCache = new Dictionary<string, BinaryWriter>();

                try
                {
                    foreach (var item in logQueue.GetConsumingEnumerable(token))
                    {
                        try
                        {
                            // Determine target file path for this sensor
                            string filePath = GetLogFilePath(item.sensor, logInFolder, snapshotLogPath, snapshotSelectedDirectory, snapshotFullBaseName);

                            if (snapshotLogFileFormat == LogFileFormat.Binary)
                            {
                                if (!binaryWriterCache.TryGetValue(filePath, out var binaryWriter))
                                {
                                    Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                                    binaryWriter = new BinaryWriter(new FileStream(filePath, FileMode.Append, FileAccess.Write, FileShare.Read, 1024 * 1024));
                                    binaryWriterCache[filePath] = binaryWriter;
                                }

                                WriteDataToBinary(binaryWriter, filePath, item.time, item.current, item.voltage, item.sensor);
                                binaryWriter.Flush();
                            }
                            else
                            {
                                // Get or create the cached StreamWriter
                                if (!writerCache.TryGetValue(filePath, out var writer))
                                {
                                    Directory.CreateDirectory(Path.GetDirectoryName(filePath));
                                    writer = new StreamWriter(new FileStream(filePath, FileMode.Append, FileAccess.Write, FileShare.Read, 1024 * 1024))
                                    {
                                        AutoFlush = false
                                    };
                                    writerCache[filePath] = writer;
                                }

                                WriteDataToCSV(writer, filePath, item.time, item.current, item.voltage, item.sensor);
                                writer.Flush();
                            }
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Logging error: {ex.Message}");
                        }
                    }
                }
                catch (OperationCanceledException)
                {
                    // Expected on cancellation — safe to ignore
                }
                finally
                {
                    // Dispose all cached writers
                    foreach (var writer in writerCache.Values)
                    {
                        writer.Dispose();
                    }
                    foreach (var writer in binaryWriterCache.Values)
                    {
                        writer.Dispose();
                    }
                    lock (filesWithHeadersLock)
                    {
                        filesWithHeaders.Clear();
                    }

                    isLoggingWorkerRunning = false;
                    IsLoggerBusy?.Invoke(this, isLoggingWorkerRunning);
                }
            }, token);
        }

        private void WriteDataToCSV (
            StreamWriter writer,
            string path,
            double[] timeArray,
            double[] currentArray,
            double[] voltageArray,
            string sensorName)
        {
            // Validate input array lengths
            if (timeArray.Length != currentArray.Length || currentArray.Length != voltageArray.Length)
            {
                Debug.WriteLine("All arrays must have the same length.");
                return;
            }

            // Write header if not written yet (thread-safe)
            bool writeHeader = false;
            lock (filesWithHeadersLock)
            {
                if (!filesWithHeaders.Contains(path))
                {
                    filesWithHeaders.Add(path);
                    writeHeader = true;
                }
            }
            if (writeHeader)
            {
                string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fffffff");
                writer.BaseStream.Seek(0, SeekOrigin.End); // Ensure append
                writer.WriteLine(timestamp);
                writer.WriteLine("t (s), i (A), v (V)");
            }

            var batchBuilder = new StringBuilder(Math.Min(timeArray.Length * 40, 1024 * 1024));

            // Write all values
            for (int i = 0; i < timeArray.Length; i++)
            {
                batchBuilder.AppendFormat(InvariantCulture, "{0,0:F8}, {1,0:E6}, {2,0:F3}",
                    timeArray[i], currentArray[i], voltageArray[i]);
                batchBuilder.AppendLine();
            }

            writer.Write(batchBuilder.ToString());
        }

        private void WriteDataToBinary (
            BinaryWriter writer,
            string path,
            double[] timeArray,
            double[] currentArray,
            double[] voltageArray,
            string sensorName)
        {
            if (timeArray.Length != currentArray.Length || currentArray.Length != voltageArray.Length)
            {
                Debug.WriteLine("All arrays must have the same length.");
                return;
            }

            bool writeHeader = false;
            lock (filesWithHeadersLock)
            {
                if (!filesWithHeaders.Contains(path))
                {
                    filesWithHeaders.Add(path);
                    writeHeader = true;
                }
            }

            if (writeHeader)
            {
                writer.Write(Encoding.ASCII.GetBytes("PABIN1\0\0"));
                writer.Write(DateTime.UtcNow.Ticks);
                writer.Write(3); // t, i, v
                writer.Write(sizeof(double));
                writer.Write(0); // reserved
            }

            for (int i = 0; i < timeArray.Length; i++)
            {
                writer.Write(timeArray[i]);
                writer.Write(currentArray[i]);
                writer.Write(voltageArray[i]);
            }
        }

        private string GetLogFilePath (
            string sensorName,
            bool useFolderStructure,
            string baseLogPath,
            string baseDirectory,
            string baseName)
        {
            if (!useFolderStructure)
                return baseLogPath;

            if (string.IsNullOrEmpty(sensorName))
                throw new ArgumentException("Sensor name is required when using folder structure.");

            string folderPath = Path.Combine(baseDirectory, baseName);
            Directory.CreateDirectory(folderPath);
            return Path.Combine(folderPath, $"{sensorName}{GetLogFileExtension()}");
        }

        private void ResetLogQueueIfNeeded ()
        {
            if (logQueue == null || logQueue.IsAddingCompleted)
                logQueue = new BlockingCollection<(double[] time, double[] current, double[] voltage, string sensor)>(MaxQueuedLogBatches);
        }
    }
}
