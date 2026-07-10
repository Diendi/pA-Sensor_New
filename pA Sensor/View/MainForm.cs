using pA_Sensor.Presenter.ConfigurationUtils;
using pA_Sensor.Model.Logger;
using ScottPlot.WinForms;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace pA_Sensor.View
{
    /// <summary>
    /// Main form for the pA Sensor application. Handles UI logic, sensor configuration, and plot management.
    /// </summary>
    public partial class MainForm : Form, IMainView
    {
        #region Variables

        private Dictionary<string, UserInputDTO> sensorSelection = new Dictionary<string, UserInputDTO>();
        private Dictionary<string, Dictionary<string, FormsPlot>> plots = new Dictionary<string, Dictionary<string, FormsPlot>>();

        private bool isLoggingEnabled = false; //logging status
        private bool isEditingComboBox = false; //flag to toggle editing of cbSensorId
        private bool isLoggerBusy = false; //flag to track the logger status
        private bool hasActiveCommunicationConnection = false;
        private string activeCommunicationConnection = null;
        private DateTime? lastCommunicationDataReceivedAt = null;
        private string selectedSensorId = null;
        private string newSensorName = null;

        // Object used to lock ComboBox access across threads
        private readonly object comboBoxLock = new object();

        /// <summary>
        /// Stores the latest buffer values to be displayed at intervals.
        /// </summary>
        private Dictionary<string, (int, int)> latestBufferValues = new Dictionary<string, (int, int)>();
        private long bytesReceivedSinceRateUpdate = 0;
        private long parsedSamplesSinceRateUpdate = 0;
        private DateTime lastThroughputUpdate = DateTime.Now;

        /// <summary>
        /// Buffer update interval in milliseconds.
        /// </summary>
        private const int BufferUpdateIntervalMs = 500;

        #endregion

        private const string DefaultWindowTitle = "pA-Sensor v3";

        #region Events

        public event EventHandler<SerialCommandEventArgs> SerialCommandIssued;
        public event EventHandler<LogCommandEventArgs> LogCommandIssued;
        public event EventHandler<SensorCommandEventArgs> SensorCommandIssued;
        public event EventHandler<PlotEventArgs> OnPlotEvent;

        // Add the event for power supply commands
        public event EventHandler<PowerSupplyCommandEventArgs> PowerSupplyCommandIssued;

        #endregion

        public bool IsPlottingEnabled => !cbHidePlots.Checked;

        #region Constructor

        /// <summary>
        /// Initializes a new instance of the <see cref="MainForm"/> class.
        /// </summary>
        public MainForm ()
        {
            InitializeComponent();
            cbLogFileFormat.SelectedIndex = 0;
            btnAddConnection.Click += btnStartMeasurement_Click;
            cbHidePlots.CheckedChanged += cbHidePlots_CheckedChanged;
            InitializeUIElements();
            InitializeDropdownsFromConfigurationMapper();
            InitializeBufferUpdateTimer();

        }

        /// <summary>
        /// Initializes the buffer update timer.
        /// </summary>
        private void InitializeBufferUpdateTimer ()
        {
            bufferUpdateTimer.Interval = BufferUpdateIntervalMs;
            bufferUpdateTimer.Tick += bufferUpdateTimer_Tick;
            bufferUpdateTimer.Start();
        }

        private void bufferUpdateTimer_Tick (object sender, EventArgs e)
        {
            UpdateTrafficIndicators();
        }

        private void cbHidePlots_CheckedChanged (object sender, EventArgs e)
        {
            SetPlotVisibility(!cbHidePlots.Checked);
        }

        private void btnInfo_Click (object sender, EventArgs e)
        {
            string infoPath = Path.Combine(Application.StartupPath, "pA-Sensor-Info.txt");
            string initialText = File.Exists(infoPath)
                ? File.ReadAllText(infoPath)
                : "Hier kannst du deine Anleitung fuer die Bedienung des pA-Sensor-Programms eintragen.";

            using (var infoForm = new Form())
            using (var textBox = new TextBox())
            using (var saveButton = new Button())
            using (var closeButton = new Button())
            {
                infoForm.Text = "pA-Sensor Info";
                infoForm.StartPosition = FormStartPosition.CenterParent;
                infoForm.Size = new Size(800, 600);
                infoForm.MinimizeBox = false;
                infoForm.MaximizeBox = true;

                textBox.Multiline = true;
                textBox.ScrollBars = ScrollBars.Both;
                textBox.AcceptsReturn = true;
                textBox.AcceptsTab = true;
                textBox.WordWrap = true;
                textBox.Text = initialText;
                textBox.Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right;
                textBox.Location = new Point(12, 12);
                textBox.Size = new Size(infoForm.ClientSize.Width - 24, infoForm.ClientSize.Height - 62);

                saveButton.Text = "Save";
                saveButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
                saveButton.Size = new Size(100, 30);
                saveButton.Location = new Point(infoForm.ClientSize.Width - 224, infoForm.ClientSize.Height - 42);
                saveButton.Click += (s, args) =>
                {
                    File.WriteAllText(infoPath, textBox.Text);
                    MessageBox.Show("Info text saved.", "Info", MessageBoxButtons.OK, MessageBoxIcon.Information);
                };

                closeButton.Text = "Close";
                closeButton.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
                closeButton.Size = new Size(100, 30);
                closeButton.Location = new Point(infoForm.ClientSize.Width - 112, infoForm.ClientSize.Height - 42);
                closeButton.Click += (s, args) => infoForm.Close();

                infoForm.Controls.Add(textBox);
                infoForm.Controls.Add(saveButton);
                infoForm.Controls.Add(closeButton);

                infoForm.ShowDialog(this);
            }
        }

        private void SetPlotVisibility (bool visible)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => SetPlotVisibility(visible)));
                return;
            }

            scConfigTab.Panel2Collapsed = !visible;
            panelResultsPlots.Visible = visible;
        }

        /// <summary>
        /// Handles the buffer update timer tick event to update the buffer display at intervals.
        /// </summary>
        /// <param name="sender">The timer object.</param>
        /// <param name="e">Event arguments.</param>
        

        /// <summary>
        /// Updates the buffer progress bar using the latest stored buffer values.
        /// </summary>
        

        #endregion

        #region Initialization

        /// <summary>
        /// Initializes the form and sets up the necessary components.
        /// </summary>
        public void InitForm ()
        {
            SerialCommandIssued?.Invoke(this, new SerialCommandEventArgs(SerialCommandType.RefreshPorts)); //fire event to refresh serial ports

            //Implement a FormsPlot for the power supply display using the same logic as in AddNewSensors
            // Create and cache plot controls once
            string key = MeasurementType.PowerSupply.ToString(); // Unique key for the power supply display
            plots[key] = new Dictionary<string, FormsPlot>();
            var mainPlot = new FormsPlot { Dock = DockStyle.Fill };
            plots[key]["main"] = mainPlot;
            var powerSupplyPlot = new FormsPlot { Dock = DockStyle.Fill };
            plots[key][PlotIDMapper.SubPlotIds[MeasurementType.PowerSupply]] = powerSupplyPlot;
            OnPlotEvent?.Invoke(this, new PlotEventArgs(
                PlotEventType.Create,
                key,
                "Matsusada Power Supply",
                plots[key]
            ));
        }

        /// <summary>
        /// Initializes configuration comboboxes with available options and sets up UI defaults.
        /// </summary>
        private void InitializeUIElements ()
        {
            //title string
            this.Text = $"{DefaultWindowTitle} - TCP waiting for data";

            //set selected directory label to ""
            lblSelectedDirectory.Text = "";

            //set default baud rate
            label12.Text = "TCP Port:";
            tbBaudRate.Text = "52431";
            tbBaudRate.ReadOnly = true;
            btnAddConnection.Text = "Start Measurement";

            //debugging labels and stuff

            //Multimeter
            lblVoltMeter.Text = ""; //init to no data displayed
            lblCurrMeter.Text = "";

            // Disable Power supply controls
            btnRemote.Enabled = false;
            btnDisable.Enabled = false;
            btnClear.Enabled = false;
            //btnWrite.Enabled = false;
            //btnRead.Enabled = false;
            dataGridView.Enabled = false;
            cbStartLoggingWithSequence.Enabled = false;
            cbStopLoggingWithSequence.Enabled = false;
            numericUpDown1.Enabled = false;
            btnLoad.Enabled = false;
            btnStart.Enabled = false;

            // Tooltips for Connection Controls


            // Tooltips for Resetting Measurements
            toolTip.SetToolTip(btnResetAllMeasurements, "Resets the plots of all measurements. Also sets the time to 0.");

            // Tooltips for Logging Controls
            toolTip.SetToolTip(lblSelectedDirectory, "Files will be logged to this Directory.");
            toolTip.SetToolTip(btnLoggingControl, "Start Logging.");
            toolTip.SetToolTip(tbLogFileName, "Files will be logged to this path.");
            toolTip.SetToolTip(btnOpenFileDialog, "Browse folders to select directory and files for logging.");
            toolTip.SetToolTip(cbAutoFileNumbering, "Determines whether the Foldername/Filename should be automatically enumerated after logging.");
            toolTip.SetToolTip(cbSaveToFolder, "Determines whether the measurement will be logged into a file (works only for one sensor) or into a folder (recommended for multiple sensors).");
            toolTip.SetToolTip(cbLogFileFormat, "Select CSV for readable text files or Binary for faster and smaller measurement files.");

            // Tooltips for Sensor Configuration
            toolTip.SetToolTip(cbSensorId, "Select the sensor you wish to configure.");
            toolTip.SetToolTip(btnRenameSensor, "Rename the selected Sensor. The Sensorname will be used as Filename when logging to folders.");
            toolTip.SetToolTip(lblSamplingRate, "Sampling rate in samples per second.");
            toolTip.SetToolTip(tbSamplingRate, "Sampling rate in samples per second. Adequate values depend on the connected sensor firmware.");
            toolTip.SetToolTip(lblCalibration, "Select a Sensorcalibration.");
            toolTip.SetToolTip(cbCalibration, "This modifies the resulting values using individual multipliers for current and voltage specific to the respective selected range.");
            toolTip.SetToolTip(lblInputType, "Select the adjusted Input type (AC or DC).");
            toolTip.SetToolTip(cbInputType, "This has to match the adjustment on the sensor!");
            toolTip.SetToolTip(lblCurrMeasRange, "Select the adjusted Current Measurement Range.");
            toolTip.SetToolTip(lbPGAMode, "Select the Gain Mode of your choice.");
            toolTip.SetToolTip(cbPGAMode, "Either sets the PGA to a fixed value (Manual/UnityGain) or handles the value by itself (Auto, not yet implemented)"); // TODO: Implement Auto mode
            toolTip.SetToolTip(lblPGAGain, "Select the Gain value of your choice.");
            toolTip.SetToolTip(cbPGAGain, "This magnifies the signal before it is digitalized.");
            toolTip.SetToolTip(lblVoltInConfig, "Select the configuration of the inputvoltage of the system.");
            toolTip.SetToolTip(cbVoltInConfig, "This has to match the measurement system!");
            toolTip.SetToolTip(lblVoltMeasRangeText, "Maximum Voltage that can be measured with the currently selected Voltage Input Configuration.");
            toolTip.SetToolTip(lblVoltMeasRange, "Maximum Voltage that can be measured with the currently selected Voltage Input Configuration.");
            toolTip.SetToolTip(lblPlotTime, "Maximum amount of time that the full data is displayed for both plots. (Does not affect averages.)");
            toolTip.SetToolTip(tbPlotTime, "Maximum amount of time that the full data is displayed for both plots. Maximum value: 60 seconds (Does not affect averages.)");
            toolTip.SetToolTip(lblAveragingTime, "Determines how many samples are averaged with every update.");
            toolTip.SetToolTip(tbAveragingTime, "Determines how many samples are averaged with every update.");
            toolTip.SetToolTip(lblCurrMeterText, "Average current value over the period of the last averagingTime seconds.");
            toolTip.SetToolTip(lblCurrMeter, "Average current value over the period of the last averagingTime seconds.");
            toolTip.SetToolTip(lblVoltMeterText, "Average voltage value over the period of the last averagingTime seconds.");
            toolTip.SetToolTip(lblVoltMeter, "Average voltage value over the period of the last averagingTime seconds.");
            toolTip.SetToolTip(lblTimeDeviationText, "Time deviation in seconds between actual time and time calculated by the model using the samples and samplerate.");
            toolTip.SetToolTip(lblTimeDeviation, "deviation = calculatedTime - actualTime");
            toolTip.SetToolTip(lblTimeDeviationPercentageText, "Time deviation in percent between actual time and time calculated by the model using the samples and samplerate.");
            toolTip.SetToolTip(lblTimeDeviationPercentage, "This is calculated using the TimeDeviation. Referencevalue is the total time passed since the measurement was started.");
            toolTip.SetToolTip(lblInvalidCurrentText, "Amount of invalid data in the most recent update. A high value could indicate a weak battery.");
            toolTip.SetToolTip(lblInvalidCurrent, "Amount of invalid data in the most recent update. A high value could indicate a weak battery.");
            toolTip.SetToolTip(lblInvalidVoltageText, "Amount of invalid data in the most recent update. A high value could indicate a weak battery.");
            toolTip.SetToolTip(lblInvalidVoltage, "Amount of invalid data in the most recent update. A high value could indicate a weak battery.");
            toolTip.SetToolTip(btnNull, "Applies/Removes offset from the sensor. When it is activated, the currently calculated averages are applied.");

            // Tooltips for Power Supply Controls
            toolTip.SetToolTip(cbPowerSupplyEnabled, "Establish connection to Power Supply.");
            toolTip.SetToolTip(cbStartLoggingWithSequence, "Determines whether logging is automatically started when a voltage profile is started.");
            toolTip.SetToolTip(cbStopLoggingWithSequence, "Determines whether logging is automatically stopped when a voltage profile is finished.");
            toolTip.SetToolTip(txtRead, "Most recent command sent to the Power Supply. Readonly.");
            toolTip.SetToolTip(txtStatus, "Status of the Power Supply after sending the most recent command.");
            toolTip.SetToolTip(numericUpDown1, "Manually adjust the target voltage of the Power Supply.");
            toolTip.SetToolTip(btnRemote, "Enable remote control of the power supply.");
            toolTip.SetToolTip(btnDisable, "Disable the power supply. This also sets the target voltage to 0.");
            toolTip.SetToolTip(btnLoad, "Load a voltage profile.");
            toolTip.SetToolTip(btnClear, "Clear the Power Supply plot.");
            toolTip.SetToolTip(btnStart, "Start running the selected voltage profile.");
            toolTip.SetToolTip(label2, "Time since the current element of the sequence was started. Green when holding, Red when ramping.");
            toolTip.SetToolTip(lblTimer, "Time since the current element of the sequence was started. Green when holding, Red when ramping.");
            toolTip.SetToolTip(label3, "Total time since the voltage profile was started.");
            toolTip.SetToolTip(lblElapsedTime, "Total time since the voltage profile was started.");
            toolTip.SetToolTip(lblDebug, "Debug mode can be deactivated by setting \"useMockPowerSupply\" to \"false\" in the Main Program.");
            toolTip.SetToolTip(btnAddConnection, "Send the TCP start command to the connected client.");
            toolTip.SetToolTip(btnInfo, "Open an editable info window for measurement instructions.");

            updateUi(); //update UI elements based on logging and connection status
        }

        /// <summary>
        /// Populates ComboBox controls with options from ConfigurationMapper.
        /// </summary>
        private void InitializeDropdownsFromConfigurationMapper ()
        {
            cbCalibration.Items.Clear();
            cbCalibration.Items.AddRange(ConfigurationMapper.CalibrationOptions.Keys.ToArray());

            cbInputType.Items.Clear();
            cbInputType.Items.AddRange(ConfigurationMapper.InputTypeOptions.Keys.ToArray());

            cbVoltInConfig.Items.Clear();
            cbVoltInConfig.Items.AddRange(ConfigurationMapper.VoltInputConfigOptions.Keys.ToArray());

            // Current measurement range options will be dynamically initialized based on the selected input type when the sensor is selected

            cbPGAMode.Items.Clear();
            cbPGAMode.Items.AddRange(ConfigurationMapper.PGAModeOptions.Keys.ToArray());

            cbPGAGain.Items.Clear();
            cbPGAGain.Items.AddRange(ConfigurationMapper.PGAGainOptions.Keys.ToArray());

            // Set default selections if desired
            if (cbInputType.Items.Count > 0)
                cbInputType.SelectedIndex = 0;
            if (cbVoltInConfig.Items.Count > 0)
                cbVoltInConfig.SelectedIndex = 0;
            if (cbCurrMeasRange.Items.Count > 0)
                cbCurrMeasRange.SelectedIndex = 0;
            if (cbPGAMode.Items.Count > 0)
                cbPGAMode.SelectedIndex = 0;
            if (cbPGAGain.Items.Count > 0)
                cbPGAGain.SelectedIndex = 0;
        }

        #endregion

        #region UI Update Methods

        /// <summary>
        /// Updates the UI elements based on the current logging and connection status.
        /// </summary>
        private void updateUi ()
        {
            loggingUiVisibility(); //enable/disable config controls based on logging status
            connectionUiVisibility(); //update UI elements based on connection status
            updateSensorUiState(); //update sensor UI elements based on whether a sensor is selected
        }

        /// <summary>
        /// Locks UI objects, called when logging is started.
        /// </summary>
        private void loggingUiVisibility ()
        {
            tbLogFileName.Enabled = !isLoggingEnabled; //file name textbox  
            btnOpenFileDialog.Enabled = !isLoggingEnabled; //browse button  
            cbAutoFileNumbering.Enabled = !isLoggingEnabled; //file numbering checkbox  
            cbSaveToFolder.Enabled = !isLoggingEnabled; //save to folder checkbox
            cbLogFileFormat.Enabled = !isLoggingEnabled; //log format dropdown
            btnLoggingControl.Text = !isLoggingEnabled ? "Start Logging" : "Stop Logging"; //change button text based on logging status
        }

        /// <summary>
        /// Updates the UI elements based on the serial connection status.
        /// </summary>
        private void connectionUiVisibility ()
        {
            bool hasConnection = cbConnectedPorts.Items.Count > 0;
            btnAddConnection.Enabled = hasConnection;
            btnAddConnection.Text = "Start Measurement";
            btnRefreshPorts.Enabled = true;
            cbAvailablePorts.Enabled = cbAvailablePorts.Items.Count > 0;
            cbConnectedPorts.Enabled = hasConnection;
            pbBuffer.Visible = hasConnection;

            if (!hasConnection)
            {
                lblConnectedPorts.Text = "Connected Sender:";
                lblSerialBuffer.Text = "No TCP client active";
                updateWindowTitle();
                return;
            }

            lblConnectedPorts.Text = "Connected Sender:";
            if (lastCommunicationDataReceivedAt.HasValue)
            {
                lblSerialBuffer.Text = $"TCP data received at {lastCommunicationDataReceivedAt.Value:HH:mm:ss}";
            }
            else
            {
                lblSerialBuffer.Text = "TCP client connected";
            }

            updateWindowTitle();
        }

        /// <summary>
        /// Updates sensor UI elements based on whether a sensor is selected.
        /// </summary>
        private void updateSensorUiState ()
        {
            if (InvokeRequired)
            {
                Invoke(new Action(updateSensorUiState));
                return;
            }

            // Determine if a sensor is selected
            bool isSensorSelected = cbSensorId.SelectedItem != null && !string.IsNullOrEmpty(selectedSensorId);

            btnRenameSensor.Enabled = isSensorSelected && !isLoggingEnabled;
            tbSamplingRate.Enabled = isSensorSelected && !isLoggingEnabled;
            lblSamplingRate.Enabled = isSensorSelected;
            cbCalibration.Enabled = isSensorSelected && !isLoggingEnabled;
            lblCalibration.Enabled = isSensorSelected;
            cbInputType.Enabled = isSensorSelected && !isLoggingEnabled;
            lblInputType.Enabled = isSensorSelected;
            cbCurrMeasRange.Enabled = isSensorSelected && !isLoggingEnabled;
            lblCurrMeasRange.Enabled = isSensorSelected;
            cbPGAMode.Enabled = isSensorSelected && !isLoggingEnabled;
            lbPGAMode.Enabled = isSensorSelected;
            cbVoltInConfig.Enabled = isSensorSelected && !isLoggingEnabled;
            lblVoltInConfig.Enabled = isSensorSelected;
            lblVoltMeasRange.Enabled = isSensorSelected;
            lblVoltMeasRangeText.Enabled = isSensorSelected;
            lblVoltMeter.Enabled = isSensorSelected;
            lblVoltMeterText.Enabled = isSensorSelected;
            lblCurrMeter.Enabled = isSensorSelected;
            lblCurrMeterText.Enabled = isSensorSelected;
            btnNull.Enabled = isSensorSelected && !isLoggingEnabled;
            lblPlotTime.Enabled = isSensorSelected;
            tbPlotTime.Enabled = isSensorSelected;
            lblAveragingTime.Enabled = isSensorSelected;
            tbAveragingTime.Enabled = isSensorSelected;

            // Unselect all ComboBox values if no sensor is selected
            if (!isSensorSelected)
            {
                cbInputType.SelectedIndex = -1;
                cbCurrMeasRange.SelectedIndex = -1;
                cbPGAMode.SelectedIndex = -1;
                cbPGAGain.SelectedIndex = -1;
                cbVoltInConfig.SelectedIndex = -1;
                tbSamplingRate.Text = String.Empty; // Reset sampling rate text box
                cbCalibration.SelectedIndex = -1;
                tbPlotTime.Text = ""; // Reset plot time text box
            }

            if (cbPGAMode.Text == "Unity Gain") //gain set to 1 and settings disabled
            {
                cbPGAGain.SelectedIndex = 1;
                cbPGAGain.Enabled = false;
                lblPGAGain.Enabled = false;
            }
            else if (cbPGAMode.Text == "Manual") //settings enabled, gain defaults only to 1 at startup
            {
                //cbPGAGain.SelectedIndex = 1;
                cbPGAGain.Enabled = isSensorSelected; //only enable when serial is connected
                lblPGAGain.Enabled = isSensorSelected;
            }
            else if (cbPGAMode.Text == "Auto") //gain defaults to 1 and settings disabled
            {
                cbPGAGain.SelectedIndex = 1;
                cbPGAGain.Enabled = false;
                lblPGAGain.Enabled = false;
            }
            else //when no sensor is connected
            {
                cbPGAGain.Enabled = false;
                lblPGAGain.Enabled = false;
            }
        }

        /// <summary>
        /// Abbreviates a path string to fit into a given label, thanks chatGPT.
        /// </summary>
        /// <param name="path">The path to abbreviate.</param>
        /// <param name="maxWidth">Maximum width in pixels.</param>
        /// <param name="font">Font used for measurement.</param>
        /// <returns>Abbreviated path string.</returns>
        private static string abbreviatePath (string path, int maxWidth, Font font)
        {
            if (string.IsNullOrEmpty(path) || maxWidth <= 0 || font == null)
                return path;

            const string ellipsis = "...";
            int ellipsisWidth = TextRenderer.MeasureText(ellipsis, font).Width;

            // If the full path already fits, return it
            if (TextRenderer.MeasureText(path, font).Width <= maxWidth)
                return path;

            string[] parts = path.Split('\\');

            // If the path is too short to abbreviate meaningfully, just prepend ellipsis
            if (parts.Length < 2)
                return ellipsis + path;

            // Start from beginning and end
            int leftIndex = 0;
            int rightIndex = parts.Length - 1;

            // Always include first and last parts
            string left = parts[leftIndex++] + "\\";
            string right = "\\" + parts[rightIndex--];

            int totalWidth = TextRenderer.MeasureText(left + ellipsis + right, font).Width;

            // Add more middle parts from the right side until maxWidth is exceeded
            while (leftIndex <= rightIndex)
            {
                string nextPart = "\\" + parts[rightIndex];
                int nextWidth = TextRenderer.MeasureText(left + ellipsis + nextPart + right, font).Width;

                if (nextWidth > maxWidth)
                    break;

                right = nextPart + right;
                rightIndex--;
            }

            return left + ellipsis + right;
        }

        #endregion

        #region Sensor Configuration

        /// <summary>
        /// Updates sensor configuration for data handling based on UI selection.
        /// </summary>
        /// <param name="toggleNulled">If true, toggles the nulling state.</param>
        private bool updateSensorConfig (bool toggleNulled = false)
        {
            string sensorId = null;
            if (string.IsNullOrEmpty(selectedSensorId)) // selectedSensorId is not null when the sensor is being renamed
            {
                sensorId = getSelectedSensorId();
            }
            else
            {
                sensorId = selectedSensorId;
            }

            if (string.IsNullOrEmpty(sensorId))
            {
                MessageBox.Show("Please select a sensor ID.", "No Sensor Selected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            bool nullSensor = false;
            if (sensorSelection.TryGetValue(sensorId, out var currentDTO))
            {
                if (toggleNulled)
                {
                    nullSensor = !currentDTO.IsNulled;
                }
                else
                {
                    nullSensor = currentDTO.IsNulled;
                }
            }
            else
            {
                MessageBox.Show("Sensor ID not found in selection.", "Sensor Not Found", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            var sensorName = string.IsNullOrEmpty(newSensorName) ? currentDTO.SensorName : newSensorName;
            double maxPlotTime = 0;
            TryParseTime(tbPlotTime.Text, out maxPlotTime, out _);
            double averagingTime = 0;
            TryParseTime(tbAveragingTime.Text, out averagingTime, out _);
            int samplingRate = 0;
            if (!int.TryParse(tbSamplingRate.Text, out samplingRate) || samplingRate <= 0)
            {
                MessageBox.Show("Please select a valid sampling rate.", "Invalid Sampling Rate", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }
            // Use ComboBox.SelectedItem as string for DTO
            SensorCommandIssued?.Invoke(this, new SensorCommandEventArgs(SensorCommandType.UpdateSensorConfiguration, new UserInputDTO
            {
                SensorId = sensorId,
                SensorName = sensorName,
                InputType = cbInputType.SelectedItem as string,
                VoltInput = cbVoltInConfig.SelectedItem as string,
                CurrRange = cbCurrMeasRange.SelectedItem as string,
                PGAMode = cbPGAMode.SelectedItem as string,
                PGAGain = cbPGAGain.SelectedItem as string,
                SamplingRate = samplingRate,
                CalibratedSensor = cbCalibration.SelectedItem as string,
                IsNulled = nullSensor,
                MaxPlotTime = maxPlotTime,
                AveragingTime = averagingTime,
            }));

            return true;
        }

        #endregion

        #region Event Handlers

        /// <summary>
        /// Handles the Start/Stop Logging button click event.
        /// </summary>
        private void button_LoggingControl_Click (object sender, EventArgs e)
        {
            if (string.IsNullOrEmpty(tbLogFileName.Text) || string.IsNullOrEmpty(lblSelectedDirectory.Text)) //if no file name is set, open file dialog
            {
                btOpenFileDialog_Click(sender, e); //open file dialog
            }

            if (!string.IsNullOrEmpty(tbLogFileName.Text) && !string.IsNullOrEmpty(lblSelectedDirectory.Text)) //if there is a file name is set, toggle logging
            {
                if (cbSensorId.Items.Count < 1)
                {
                    MessageBox.Show("Please connect a sensor.", "No Sensor Connected", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                LogCommandIssued?.Invoke(this, new LogCommandEventArgs(LogCommandType.ToggleLogging)); //fire event to toggle logging
            }
        }

        private void btnRefreshSerialPorts_Click (object sender, EventArgs e)
        {

        }

        private void btnStartMeasurement_Click (object sender, EventArgs e)
        {
            if (!updateSensorConfig())
                return;

            if (!TryGetSamplingRateForStart(out int samplingRate))
                return;

            SerialCommandIssued?.Invoke(
                this,
                new SerialCommandEventArgs(
                    SerialCommandType.StartMeasurement,
                    activeCommunicationConnection,
                    samplingRate: samplingRate));
        }

        private bool TryGetSamplingRateForStart (out int samplingRate)
        {
            if (!int.TryParse(tbSamplingRate.Text, out samplingRate) || samplingRate <= 0)
            {
                MessageBox.Show("Please select a valid sampling rate.", "Invalid Sampling Rate", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return false;
            }

            return true;
        }

        private void cbAutoFileNumbering_CheckedChanged (object sender, EventArgs e)
        {
            LogCommandIssued?.Invoke(this, new LogCommandEventArgs(LogCommandType.AutomaticFileNumbering, automaticFileNumbering: cbAutoFileNumbering.Checked)); //fire event to update file numbering in logger
        }

        private void cbLogFileFormat_SelectedIndexChanged (object sender, EventArgs e)
        {
            LogFileFormat format = GetSelectedLogFileFormat();
            LogCommandIssued?.Invoke(this, new LogCommandEventArgs(LogCommandType.LogFileFormatChanged, logFileFormat: format));

            if (!string.IsNullOrWhiteSpace(tbLogFileName.Text))
            {
                string baseName = Path.GetFileNameWithoutExtension(tbLogFileName.Text);
                string extension = format == LogFileFormat.Binary ? ".pabin" : ".csv";
                tbLogFileName.Text = baseName + extension;
            }
        }

        private LogFileFormat GetSelectedLogFileFormat ()
        {
            return string.Equals(cbLogFileFormat.SelectedItem as string, "Binary", StringComparison.OrdinalIgnoreCase)
                ? LogFileFormat.Binary
                : LogFileFormat.Csv;
        }

        private void btOpenFileDialog_Click (object sender, EventArgs e)
        {
            string fileName = tbLogFileName.Text;
            if (cbSaveToFolder.Checked)
            {
                using (var folderDialog = new FolderBrowserDialog())
                {
                    folderDialog.Description = "Select a folder or the parent for a new folder";
                    folderDialog.ShowNewFolderButton = true;

                    if (folderDialog.ShowDialog() == DialogResult.OK)
                    {
                        string selectedPath = folderDialog.SelectedPath;
                        string folderName = fileName?.Trim();

                        if (string.IsNullOrEmpty(folderName))
                        {
                            // Prompt only if tbLogFileName is empty
                            folderName = PromptForFolderName("Enter a new folder name (leave empty to use selected folder):", "Folder Name").Trim();
                        }

                        string finalPath = selectedPath;
                        if (!string.IsNullOrEmpty(folderName))
                        {
                            finalPath = Path.Combine(selectedPath, folderName);
                        }

                        // Do NOT create the folder here; just pass the path to the logger
                        LogCommandIssued?.Invoke(this, new LogCommandEventArgs(LogCommandType.PathChanged, finalPath));
                    }
                }
            }
            else
            {
                // File mode
                using (SaveFileDialog saveFileDialog = new SaveFileDialog())
                {
                    if (GetSelectedLogFileFormat() == LogFileFormat.Binary)
                    {
                        saveFileDialog.Filter = "pA Binary Files (*.pabin)|*.pabin|All Files (*.*)|*.*";
                        saveFileDialog.DefaultExt = "pabin";
                    }
                    else
                    {
                        saveFileDialog.Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*";
                        saveFileDialog.DefaultExt = "csv";
                    }

                    saveFileDialog.FileName = fileName;
                    if (saveFileDialog.ShowDialog() == DialogResult.OK)
                    {
                        string fullFilePath = saveFileDialog.FileName;
                        LogCommandIssued?.Invoke(this, new LogCommandEventArgs(LogCommandType.PathChanged, fullFilePath));
                    }
                }
            }
        }

        /// <summary>
        /// Prompts the user for a folder name using a simple input dialog.
        /// </summary>
        private string PromptForFolderName (string text, string caption)
        {
            using (Form prompt = new Form())
            {
                prompt.Width = 400;
                prompt.Height = 150;
                prompt.Text = caption;
                Label textLabel = new Label() { Left = 10, Top = 10, Text = text, Width = 360 };
                TextBox inputBox = new TextBox() { Left = 10, Top = 35, Width = 360 };
                Button confirmation = new Button() { Text = "OK", Left = 210, Width = 80, Top = 70, DialogResult = DialogResult.OK };
                Button cancel = new Button() { Text = "Cancel", Left = 290, Width = 80, Top = 70, DialogResult = DialogResult.Cancel };
                prompt.Controls.Add(textLabel);
                prompt.Controls.Add(inputBox);
                prompt.Controls.Add(confirmation);
                prompt.Controls.Add(cancel);
                prompt.AcceptButton = confirmation;
                prompt.CancelButton = cancel;

                var result = prompt.ShowDialog();
                return result == DialogResult.OK ? inputBox.Text : "";
            }
        }

        private void cbInputType_SelectionChangeCommitted (object sender, EventArgs e)
        {
            //adjust combo box contents then update config to represent selected/displayed config
            updateSensorConfig();
        }

        private void cbMeasRange_SelectionChangeCommitted (object sender, EventArgs e)
        {
            //just update sensor config
            updateSensorConfig();
        }

        private void cbPGAMode_SelectionChangeCommitted (object sender, EventArgs e)
        {
            updateSensorConfig();
        }

        private void cbPGAGain_SelectionChangeCommitted (object sender, EventArgs e)
        {
            updateSensorConfig();
        }

        private void cbVoltInConfig_SelectionChangeCommitted (object sender, EventArgs e)
        {
            updateSensorConfig();
        }

        private void cbSamplingRate_SelectionChangeCommitted (object sender, EventArgs e)
        {
            updateSensorConfig();
        }

        private void tbSamplingRate_KeyDown (object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
                updateSensorConfig();
            else if (e.KeyCode == Keys.Escape)
                tbSamplingRate.Text = sensorSelection[selectedSensorId].SamplingRate.ToString(); //reset to previous value if escape is pressed
        }

        private void cbResolution_SelectionChangeCommitted (object sender, EventArgs e)
        {
            updateSensorConfig();
        }

        private void cbCalibration_SelectionChangeCommitted (object sender, EventArgs e)
        {
            updateSensorConfig();
        }

        private void btnLoadFile_Click (object sender, EventArgs e)
        {
            throw new NotImplementedException("Load file functionality has been removed.");
        }

        private void cbSensorId_SelectedIndexChanged (object sender, EventArgs e)
        {
            selectedSensorId = getSelectedSensorId();
            if (string.IsNullOrEmpty(selectedSensorId))
            {
                return; // No sensor selected
            }

            UpdateConfigTabPlots(selectedSensorId);

            UpdateSelectedValues(selectedSensorId);
        }

        private void tabControl_SelectedIndexChanged (object sender, EventArgs e)
        {
            if (tabControl.SelectedTab == tabPageConfig)
            {
                // Update the configuration tab with the selected sensor's plots
                UpdateConfigTabPlots(selectedSensorId);
            }
            else if (tabControl.SelectedTab == tabPageResults)
            {
                // Update the results tab with all sensors' plots
                UpdateResultsTabPlots();
            }
            else if (tabControl.SelectedTab == tabPagePowerSupply)
            {
                UpdatePowerSupplyTabPlots();
            }
        }

        private void btnNull_Click (object sender, EventArgs e)
        {
            updateSensorConfig(true); //update sensor config and toggle nulling
        }


        private void cbAvailablePorts_SelectionChangeCommitted (object sender, EventArgs e)
        {
            updateUi(); //update UI elements
        }

        private void cbConnectedPorts_SelectionChangeCommitted (object sender, EventArgs e)
        {
            updateUi(); //update UI elements
        }

        private void btnResetAllMeasurements_Click (object sender, EventArgs e)
        {
            SensorCommandIssued?.Invoke(this, new SensorCommandEventArgs(SensorCommandType.ResetAllMeasurements)); //fire event to reset all measurements
        }

        // --- Power Supply Event Handlers ---

        private async void btnRemote_Click (object sender, EventArgs e)
        {
            PowerSupplyCommandIssued?.Invoke(this, new PowerSupplyCommandEventArgs(PowerSupplyCommandType.RemoteInit));
        }

        private void btnDisable_Click (object sender, EventArgs e)
        {
            PowerSupplyCommandIssued?.Invoke(this, new PowerSupplyCommandEventArgs(PowerSupplyCommandType.DisableRemote));
        }

        private void btnLoad_Click (object sender, EventArgs e)
        {
            using (OpenFileDialog openFileDialog = new OpenFileDialog())
            {
                openFileDialog.Filter = "CSV Files (*.csv)|*.csv|All Files (*.*)|*.*";
                // Set the initial directory to the "Voltage Profiles" folder relative to the executable
                string voltageProfilesPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, @"..\..\Voltage Profiles");
                openFileDialog.InitialDirectory = Path.GetFullPath(voltageProfilesPath);

                if (openFileDialog.ShowDialog() == DialogResult.OK)
                {
                    string filePath = openFileDialog.FileName;
                    PowerSupplyCommandIssued?.Invoke(this, new PowerSupplyCommandEventArgs(
                        PowerSupplyCommandType.LoadProfile,
                        filePath: filePath));
                }
            }
        }

        private void numericUpDown1_ValueChanged (object sender, EventArgs e)
        {
            PowerSupplyCommandIssued?.Invoke(this, new PowerSupplyCommandEventArgs(
                PowerSupplyCommandType.SetVoltage,
                voltage: (double)numericUpDown1.Value));
        }

        private async void btnStart_Click (object sender, EventArgs e)
        {
            if (btnStart.Text == "Start")
            {
                PowerSupplyCommandIssued?.Invoke(this, new PowerSupplyCommandEventArgs(
                    PowerSupplyCommandType.StartSequence,
                    startLogging: cbStartLoggingWithSequence.Checked,
                    stopLoggingAfterSequence: cbStopLoggingWithSequence.Checked));
            }
            else
            {
                PowerSupplyCommandIssued?.Invoke(this, new PowerSupplyCommandEventArgs(
                    PowerSupplyCommandType.StopSequence,
                    stopLoggingAfterSequence: cbStopLoggingWithSequence.Checked));
                await Task.Delay(100);
            }
        }

        private void btnClear_Click (object sender, EventArgs e)
        {
            PowerSupplyCommandIssued?.Invoke(this, new PowerSupplyCommandEventArgs(PowerSupplyCommandType.Clear));
        }

        private void btnWrite_Click (object sender, EventArgs e)
        {
            // Removed Feature
            //PowerSupplyCommandIssued?.Invoke(this, new PowerSupplyCommandEventArgs(
            //    PowerSupplyCommandType.Write,
            //    commandString: txtWrite.Text));
        }

        private void btnRead_Click (object sender, EventArgs e)
        {
            // Removed Feature
            //PowerSupplyCommandIssued?.Invoke(this, new PowerSupplyCommandEventArgs(PowerSupplyCommandType.Read));
        }

        private void cbPowerSupplyEnabled_CheckedChanged (object sender, EventArgs e)
        {
            if (sensorSelection.Count > 0)
            {
                cbStartLoggingWithSequence.Checked = cbPowerSupplyEnabled.Checked;
                cbStopLoggingWithSequence.Checked = cbPowerSupplyEnabled.Checked;
            }

            if (cbPowerSupplyEnabled.Checked)
            {
                // Open the power supply connection
                PowerSupplyCommandIssued?.Invoke(this, new PowerSupplyCommandEventArgs(PowerSupplyCommandType.Open));
            }
            else
            {
                // Close the power supply connection
                PowerSupplyCommandIssued?.Invoke(this, new PowerSupplyCommandEventArgs(PowerSupplyCommandType.Close));
            }
        }

        /// <summary>
        /// Updates the Power Supply tab to show the power supply plot.
        /// </summary>
        private void UpdatePowerSupplyTabPlots ()
        {
            // Clear previous controls to avoid duplicates
            scPowerSupplyDisplay.Panel2.Controls.Clear();

            // "PowerSupply" is the key used in InitForm for the power supply plots
            if (plots.TryGetValue(MeasurementType.PowerSupply.ToString(), out var psPlots) && psPlots.TryGetValue("main", out var mainPlot))
            {
                scPowerSupplyDisplay.Panel2.Controls.Add(mainPlot);
            }
        }
        #endregion

        #region IMainView Implementation

        /// <summary>
        /// Updates the visual elements related to logging.
        /// </summary>
        /// <param name="path">The file path for logging.</param>
        /// <param name="loggingEnabled">Indicates whether logging is enabled.</param>
        public void UpdateLogElements (string path, bool loggingEnabled)
        {
            // Ensure thread safety: marshal to UI thread if necessary
            if (InvokeRequired)
            {
                Invoke(new Action(() => UpdateLogElements(path, loggingEnabled)));
                return;
            }

            isLoggingEnabled = loggingEnabled;

            if (string.IsNullOrWhiteSpace(path))
            {
                tbLogFileName.Text = string.Empty;
                lblSelectedDirectory.Text = string.Empty;
            }
            else
            {
                tbLogFileName.Text = Path.GetFileName(path);
                lblSelectedDirectory.Text = abbreviatePath(Path.GetDirectoryName(path), lblSelectedDirectory.MaximumSize.Width - 10, lblSelectedDirectory.Font);
            }

            updateUi();
        }

        /// <summary>
        /// Updates the available port names for serial communication.
        /// </summary>
        /// <param name="portNames">Array of available port names.</param>
        public void UpdatePortNames (string[] portNames)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => UpdatePortNames(portNames)));
                return;
            }

            cbAvailablePorts.Items.Clear();
            if (portNames != null && portNames.Length > 0)
            {
                cbAvailablePorts.Items.AddRange(portNames);
                cbAvailablePorts.SelectedIndex = 0;
            }

            updateUi();
        }

        public void UpdateSerialConnections (string[] connectedPorts)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => UpdateSerialConnections(connectedPorts)));
                return;
            }

            cbConnectedPorts.Items.Clear();
            if (connectedPorts != null && connectedPorts.Length > 0)
            {
                cbConnectedPorts.Items.AddRange(connectedPorts);
                cbConnectedPorts.SelectedIndex = 0;
                activeCommunicationConnection = connectedPorts[0];
                hasActiveCommunicationConnection = true;
            }
            else
            {
                activeCommunicationConnection = null;
                hasActiveCommunicationConnection = false;
                lastCommunicationDataReceivedAt = null;
            }

            updateUi();
        }

        /// <summary>
        /// Updates the buffer values in the GUI, but only stores them for intervalled display.
        /// </summary>
        /// <param name="comBufferValues">Dictionary mapping port names to tuples containing the current and maximum buffer values.</param>
        public void UpdateBuffers (Dictionary<string, (int, int)> comBufferValues)
        {
            // Ensure thread safety: marshal to UI thread if necessary
            if (InvokeRequired)
            {
                BeginInvoke(new Action(() => UpdateBuffers(comBufferValues)));
                return;
            }

            latestBufferValues = comBufferValues == null
                ? new Dictionary<string, (int, int)>()
                : new Dictionary<string, (int, int)>(comBufferValues);

            if (comBufferValues != null && comBufferValues.Count > 0)
            {
                bytesReceivedSinceRateUpdate += comBufferValues.Values.Sum(values => values.Item1);
                lastCommunicationDataReceivedAt = DateTime.Now;
                updateWindowTitle();
                connectionUiVisibility();
            }
            // Do not update pbBuffer here; handled by timer.
        }

        private void UpdateTrafficIndicators ()
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(UpdateTrafficIndicators));
                return;
            }

            if (latestBufferValues.Count > 0)
            {
                var values = latestBufferValues.Values.First();
                pbBuffer.Maximum = Math.Max(1, values.Item2);
                pbBuffer.Value = Math.Min(pbBuffer.Maximum, Math.Max(0, values.Item1));
            }
            else
            {
                pbBuffer.Value = 0;
            }

            DateTime now = DateTime.Now;
            double elapsedSeconds = (now - lastThroughputUpdate).TotalSeconds;
            if (elapsedSeconds <= 0)
                return;

            long bytes = bytesReceivedSinceRateUpdate;
            bytesReceivedSinceRateUpdate = 0;
            lastThroughputUpdate = now;

            double bytesPerSecond = bytes / elapsedSeconds;
            long parsedSamples = System.Threading.Interlocked.Exchange(ref parsedSamplesSinceRateUpdate, 0);
            double samplesPerSecond = parsedSamples / elapsedSeconds;

            lblTcpDataRate.Text = $"TCP rate: {FormatByteRate(bytesPerSecond)}";
            lblTcpSampleRate.Text = $"Parsed samples: {samplesPerSecond:F0} S/s";
        }

        public void UpdateParsedSampleCount (int sampleCount)
        {
            if (sampleCount <= 0)
                return;

            System.Threading.Interlocked.Add(ref parsedSamplesSinceRateUpdate, sampleCount);
        }

        private static string FormatByteRate (double bytesPerSecond)
        {
            if (bytesPerSecond >= 1024 * 1024)
                return $"{bytesPerSecond / (1024 * 1024):F2} MB/s";
            if (bytesPerSecond >= 1024)
                return $"{bytesPerSecond / 1024:F1} kB/s";

            return $"{bytesPerSecond:F0} B/s";
        }

        private void updateWindowTitle ()
        {
            string suffix;
            if (!hasActiveCommunicationConnection)
            {
                suffix = "TCP waiting for data";
            }
            else if (lastCommunicationDataReceivedAt.HasValue)
            {
                suffix = $"TCP data received from {activeCommunicationConnection} at {lastCommunicationDataReceivedAt.Value:HH:mm:ss}";
            }
            else
            {
                suffix = $"TCP client connected: {activeCommunicationConnection}";
            }

            Text = $"{DefaultWindowTitle} - {suffix}";
        }

        /// <summary>
        /// Updates the visual elements related to sensor configuration.
        /// </summary>
        /// <param name="dto">The Data Transfer Object (DTO) containing the sensor configuration.</param>
        public void UpdateSensor (UserInputDTO dto)
        {
            // Ensure thread safety: marshal to UI thread if necessary
            if (InvokeRequired)
            {
                Invoke(new Action(() => UpdateSensor(dto)));
                return;
            }

            if (sensorSelection.TryGetValue(dto.SensorId, out var existingDto))
            {
                // Update the existing sensor's properties
                sensorSelection[dto.SensorId] = new UserInputDTO(dto);
            }

            if (selectedSensorId == dto.SensorId)
            {
                UpdateSelectedValues(selectedSensorId);
            }
        }

        /// <summary>
        /// Updates existing sensors in the GUI.
        /// </summary>
        /// <param name="sensors">Dictionary of sensors to update.</param>
        public void UpdateSensors (Dictionary<string, UserInputDTO> sensors)
        {
            // Ensure thread safety: marshal to UI thread if necessary
            if (InvokeRequired)
            {
                Invoke(new Action(() => UpdateSensors(sensors)));
                return;
            }

            AddNewSensors(sensors);
            RemoveStaleSensors(sensors);
            UpdateSensorComboBox();

            if (tabControl.SelectedTab == tabPageConfig)
            {
                // Update the configuration tab with the selected sensor's plots
                UpdateConfigTabPlots(selectedSensorId);
            }
            else if (tabControl.SelectedTab == tabPageResults)
            {
                // Update the results tab with all sensors' plots
                UpdateResultsTabPlots();
            }
        }

        /// <summary>
        /// Shows average values, used for zeroing the sensor.
        /// </summary>
        /// <param name="averageCurrent">Average current value.</param>
        /// <param name="currentUnit">Current unit.</param>
        /// <param name="averageVoltage">Average voltage value.</param>
        /// <param name="voltageUnit">Voltage unit.</param>
        public void ShowAverages (string sensorId, double averageCurrent, string currentUnit, double averageVoltage, string voltageUnit)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => ShowAverages(sensorId, averageCurrent, currentUnit, averageVoltage, voltageUnit)));
                return;
            }
            if (selectedSensorId != sensorId)
                return;
            // Only update if the selected sensor matches
            lblCurrMeter.Text = $"{averageCurrent:F3} {currentUnit}";
            lblVoltMeter.Text = $"{averageVoltage:F3} {voltageUnit}";
        }

        /// <summary>
        /// Updates the UI to display the percentage of invalid current and voltage data for the specified sensor.
        /// </summary>
        /// <remarks>This method updates the UI only if the specified <paramref name="sensorId"/> matches
        /// the currently selected sensor. If the method is called from a thread other than the UI thread, it will
        /// invoke itself on the UI thread.</remarks>
        /// <param name="sensorId">The unique identifier of the sensor whose data is being analyzed.</param>
        /// <param name="invalidCurrentPercentage">The percentage of invalid current data, formatted as a double.</param>
        /// <param name="invalidVoltagePercentage">The percentage of invalid voltage data, formatted as a double.</param>
        public void ShowInvalidDataPercentage (string sensorId, double invalidCurrentPercentage, double invalidVoltagePercentage)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => ShowInvalidDataPercentage(sensorId, invalidCurrentPercentage, invalidVoltagePercentage)));
                return;
            }
            if (selectedSensorId != sensorId)
                return; // Only update if the selected sensor matches
            // Update the UI with the invalid data percentages
            lblInvalidCurrent.Text = $"{invalidCurrentPercentage:F2}% Invalid Current Data";
            lblInvalidVoltage.Text = $"{invalidVoltagePercentage:F2}% Invalid Voltage Data";
        }

        /// <inheritdoc />
        public void AddListEntry (string entry)
        {
            if (listBoxValues.InvokeRequired)
            {
                listBoxValues.Invoke((MethodInvoker)(() => AddListEntry(entry)));
                return;
            }
            listBoxValues.Items.Add(entry);
            listBoxValues.TopIndex = listBoxValues.Items.Count - 1;
        }

        /// <inheritdoc />
        public void ClearList ()
        {
            if (listBoxValues.InvokeRequired)
            {
                listBoxValues.Invoke((MethodInvoker)(ClearList));
                return;
            }
            listBoxValues.Items.Clear();
        }

        /// <inheritdoc />
        public void UpdateTimerLabel (TimeSpan elapsed, string state)
        {
            if (lblTimer.InvokeRequired)
            {
                lblTimer.Invoke(new Action<TimeSpan, string>(UpdateTimerLabel), elapsed, state);
                return;
            }
            lblTimer.ForeColor = state == "Ramp" ? Color.Red : Color.Green;
            lblTimer.Text = $"{elapsed.TotalSeconds:F2} seconds";
        }

        /// <inheritdoc />
        public void UpdateElapsedTimeLabel (double elapsedTime)
        {
            if (lblElapsedTime.InvokeRequired)
            {
                lblElapsedTime.Invoke((MethodInvoker)(() => UpdateElapsedTimeLabel(elapsedTime)));
                return;
            }

            lblElapsedTime.Text = $"{elapsedTime / 1000:F2} seconds";
        }

        /// <inheritdoc />
        public void UpdateDataGrid (IList<(double Voltage, double Duration, double Rampspeed)> profile)
        {
            if (dataGridView.InvokeRequired)
            {
                dataGridView.Invoke((MethodInvoker)(() => UpdateDataGrid(profile)));
                return;
            }
            dataGridView.Rows.Clear();
            dataGridView.Columns.Clear();
            dataGridView.Columns.Add("colVoltage", "Voltage [kV]");
            dataGridView.Columns.Add("colDuration", "Duration [sec]");
            dataGridView.Columns.Add("colRampspeed", "Rampspeed [kV/sec]");
            foreach (var row in profile)
                dataGridView.Rows.Add(row.Voltage, row.Duration, row.Rampspeed);
            foreach (DataGridViewColumn column in dataGridView.Columns)
                column.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        }

        /// <inheritdoc />
        public void SetControlEnabled (string controlName, bool enabled)
        {
            var control = Controls.Find(controlName, true).FirstOrDefault();
            if (control != null)
            {
                if (control.InvokeRequired)
                    control.Invoke((MethodInvoker)(() => control.Enabled = enabled));
                else
                    control.Enabled = enabled;
            }
        }

        /// <inheritdoc />
        public void SetControlEnabled (MainViewControl controlEnum, bool enabled)
        {
            var control = GetControl(controlEnum);
            if (control != null)
            {
                if (control.InvokeRequired)
                    control.Invoke((MethodInvoker)(() => control.Enabled = enabled));
                else
                    control.Enabled = enabled;
            }
        }

        /// <inheritdoc />
        public void SetControlVisible (MainViewControl controlEnum, bool visible)
        {
            var control = GetControl(controlEnum);
            if (control != null)
            {
                if (control.InvokeRequired)
                    control.Invoke((MethodInvoker)(() => control.Visible = visible));
                else
                    control.Visible = visible;
            }
        }

        /// <inheritdoc />
        public void SetButtonBackColor (MainViewControl buttonEnum, Color color)
        {
            var ctrl = GetControl(buttonEnum) as Button;
            if (ctrl != null)
            {
                if (ctrl.InvokeRequired)
                    ctrl.Invoke((MethodInvoker)(() => ctrl.BackColor = color));
                else
                    ctrl.BackColor = color;
            }
        }

        /// <inheritdoc />
        public void SetButtonText (MainViewControl buttonEnum, string text)
        {
            var ctrl = GetControl(buttonEnum) as Button;
            if (ctrl != null)
            {
                if (ctrl.InvokeRequired)
                    ctrl.Invoke((MethodInvoker)(() => ctrl.Text = text));
                else
                    ctrl.Text = text;
            }
        }


        /// <inheritdoc />
        private Control GetControl (MainViewControl control)
        {
            switch (control)
            {
                case MainViewControl.BtnRemote: return btnRemote;
                case MainViewControl.BtnDisable: return btnDisable;
                case MainViewControl.BtnClear: return btnClear;
                //case MainViewControl.BtnWrite: return btnWrite;
                //case MainViewControl.BtnRead: return btnRead;
                //case MainViewControl.TxtWrite: return txtWrite;
                case MainViewControl.DataGridView: return dataGridView;
                case MainViewControl.CbStartLoggingWithSequence: return cbStartLoggingWithSequence;
                case MainViewControl.CbStopLoggingWithSequence: return cbStopLoggingWithSequence;
                case MainViewControl.NumericUpDown1: return numericUpDown1;
                case MainViewControl.BtnLoad: return btnLoad;
                case MainViewControl.BtnStart: return btnStart;
                case MainViewControl.lblDebug: return lblDebug;
                default: throw new ArgumentOutOfRangeException(nameof(control), control, null);
            }
        }

        /// <inheritdoc />
        public void SetButtonBackColor (string buttonName, System.Drawing.Color color)
        {
            var control = Controls.Find(buttonName, true).FirstOrDefault();
            if (control is Button btn)
            {
                if (btn.InvokeRequired)
                    btn.Invoke((MethodInvoker)(() => btn.BackColor = color));
                else
                    btn.BackColor = color;
            }
        }

        /// <inheritdoc />
        public void SetButtonText (string buttonName, string text)
        {
            var control = Controls.Find(buttonName, true).FirstOrDefault();
            if (control is Button btn)
            {
                if (btn.InvokeRequired)
                    btn.Invoke((MethodInvoker)(() => btn.Text = text));
                else
                    btn.Text = text;
            }
        }


        /// <inheritdoc />
        public void ShowStatus (string status, string message)
        {
            if (InvokeRequired)
            {
                // Marshal the entire UI update to the UI thread
                Invoke((MethodInvoker)(() => ShowStatus(status, message)));
                return;
            }

            // Perform all UI updates on the UI thread
            txtStatus.Text = status;
            txtRead.Text = message;

            if (status == "SequenceStopped")
            {
                btnStart.Text = "Start"; // Reset button text when sequence is stopped
            }
        }

        /// <inheritdoc />
        public void ShowError (string message)
        {
            if (InvokeRequired)
            {
                Invoke((MethodInvoker)(() => ShowError(message)));
                return;
            }
            MessageBox.Show(message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }

        /// <inheritdoc />
        public bool ShowMessageBoxAndGetResult (string message)
        {
            if (InvokeRequired)
            {
                bool localResult = false;
                Invoke((MethodInvoker)(() => localResult = ShowMessageBoxAndGetResult(message)));
                return localResult;
            }
            DialogResult result = MessageBox.Show(message, "Warning", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
            if (result == DialogResult.Cancel)
            {
                return false;
            }
            return true;
        }


        #endregion

        #region Plot Management

        /// <summary>
        /// Adds new sensors and their plot controls. Shared plot controls are not duplicated.
        /// </summary>
        /// <param name="sensors">Dictionary of sensors to add.</param>
        private void AddNewSensors (Dictionary<string, UserInputDTO> sensors)
        {
            foreach (var key in sensors.Keys)
            {
                if (sensorSelection.ContainsKey(key))
                {
                    if (!sensorSelection[key].Equals(sensors[key]))
                        sensorSelection[key] = sensors[key]; // Update the existing sensor if it has changed
                    continue; // Skip if the sensor is already present and unchanged
                }

                var dto = sensors[key];
                sensorSelection[key] = dto;

                if (sensorSelection.Count > 1) // Automatically enable log to folder when more than one sensor is connected
                {
                    cbSaveToFolder.Checked = true;
                }

                // Create and cache plot controls once
                plots[key] = new Dictionary<string, FormsPlot>();
                var mainPlot = new FormsPlot { Dock = DockStyle.Fill };
                plots[key]["main"] = mainPlot;

                var currentPlot = new FormsPlot { Dock = DockStyle.Fill };
                plots[key][PlotIDMapper.SubPlotIds[MeasurementType.Current]] = currentPlot;

                if (dto.MeasuresVoltage)
                {
                    var voltagePlot = new FormsPlot { Dock = DockStyle.Fill };
                    plots[key][PlotIDMapper.SubPlotIds[MeasurementType.Voltage]] = voltagePlot;
                }
                OnPlotEvent?.Invoke(this, new PlotEventArgs(
                    PlotEventType.Create,
                    key,
                    dto.SensorName,
                    plots[key]
                ));

            }

        }

        /// <summary>
        /// Removes sensors no longer present in the new list.
        /// </summary>
        /// <param name="sensors">Dictionary of current sensors.</param>
        private void RemoveStaleSensors (Dictionary<string, UserInputDTO> sensors)
        {
            var toRemove = new List<string>();

            foreach (var key in sensorSelection.Keys)
                if (!sensors.ContainsKey(key))
                    toRemove.Add(key);

            foreach (var sensorId in toRemove)
            {
                sensorSelection.Remove(sensorId);

                cbSensorId.Items.Remove(sensorId); // Remove from ComboBox

                if (this.plots.TryGetValue(sensorId, out var plots))
                {
                    foreach (var _plotType in plots.Keys)
                    {
                        if (plots.TryGetValue(_plotType, out var plot))
                        {
                            OnPlotEvent?.Invoke(this, new PlotEventArgs(
                            PlotEventType.Remove,
                             sensorId,
                                plotType: _plotType
                            ));

                            plot.Parent?.Controls.Remove(plot);
                            plot.Dispose();
                        }
                    }

                    this.plots.Remove(sensorId);
                }
            }
        }

        /// <summary>
        /// Updates the sensor ID ComboBox and retains the previous selection if still available.
        /// </summary>
        private void UpdateSensorComboBox ()
        {
            cbSensorId.Items.Clear();
            foreach (var sensor in sensorSelection) // or your DTO list
            {
                cbSensorId.Items.Add(new SensorDisplayEntry(sensor.Key, sensor.Value.SensorName));
            }

            setSelectedSensorId(selectedSensorId);

        }

        private void setSelectedSensorId (string selectedSensorId)
        {
            bool found = false;
            if (!string.IsNullOrEmpty(selectedSensorId))
            {
                foreach (var item in cbSensorId.Items)
                {
                    if (item is SensorDisplayEntry entry && entry.SensorId == selectedSensorId)
                    {
                        cbSensorId.SelectedItem = item;
                        found = true;
                        break;
                    }
                }
            }

            if (!found)
            {
                if (cbSensorId.Items.Count > 0)
                {
                    cbSensorId.SelectedIndex = 0; // Select the first available sensor
                    this.selectedSensorId = getSelectedSensorId();
                }
                else
                {
                    cbSensorId.SelectedIndex = -1; // Unselect if no sensors are available
                    this.selectedSensorId = null;
                }
            }
        }

        private string getSelectedSensorId ()
        {
            string selectedSensorId = null;
            if (cbSensorId.SelectedItem is SensorDisplayEntry selectedEntry)
            {
                selectedSensorId = selectedEntry.SensorId;
            }

            return selectedSensorId;
        }

        /// <summary>
        /// Updates the configuration tab to show plots for the selected sensor only.
        /// Ensures plots remain inside panelConfigPlots.
        /// </summary>
        /// <param name="selectedSensorId">The selected sensor ID.</param>
        private void UpdateConfigTabPlots (string selectedSensorId)
        {
            if (scConfigTab.Panel2.InvokeRequired)
            {
                scConfigTab.Panel2.Invoke(new Action(() => UpdateConfigTabPlots(selectedSensorId)));
                return;
            }

            scConfigTab.Panel2.Controls.Clear();

            if (!string.IsNullOrEmpty(selectedSensorId) &&
                this.plots.TryGetValue(selectedSensorId, out var plots))
            {
                var layout = CreateLayoutForPlots(plots["main"]);
                scConfigTab.Panel2.Controls.Add(layout);
            }
        }

        /// <summary>
        /// Updates the results tab to show all sensors and their plots inside panelResultsPlots.
        /// </summary>
        private void UpdateResultsTabPlots ()
        {
            if (panelResultsPlots.InvokeRequired)
            {
                panelResultsPlots.Invoke(new Action(UpdateResultsTabPlots));
                return;
            }

            panelResultsPlots.Controls.Clear();
            var layout = CreateLayoutForPlots(plots);
            panelResultsPlots.Controls.Add(layout);
        }

        /// <summary>
        /// Creates a layout panel for the provided plots (current, voltage).
        /// </summary>
        /// <param name="plots">Dictionary of sensor plots.</param>
        /// <returns>TableLayoutPanel containing the plots.</returns>
        private TableLayoutPanel CreateLayoutForPlots (Dictionary<string, Dictionary<string, FormsPlot>> plots)
        {
            // Select the Main plots from the Dictionary
            var mainPlots = new Dictionary<string, FormsPlot>();
            foreach (var plot in plots)
            {
                if (plot.Key == MeasurementType.PowerSupply.ToString() && cbPowerSupplyEnabled.Checked == false)
                {
                    continue; // Skip PowerSupply plots if not enabled
                }
                if (plot.Value.ContainsKey("main"))
                {
                    mainPlots[plot.Key] = plot.Value["main"];
                }
            }

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = mainPlots.Count,
                RowCount = 1,
                Height = 400,
                AutoSize = true
            };

            // Add the plots to the layout
            int i = 0;
            foreach (var plot in mainPlots)
            {
                layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / mainPlots.Count));
                layout.Controls.Add(plot.Value, i++, 0);
            }

            return layout;
        }

        /// <summary>
        /// Creates a layout panel for a single plot.
        /// </summary>
        /// <param name="plot">The plot to add.</param>
        /// <returns>TableLayoutPanel containing the plot.</returns>
        private TableLayoutPanel CreateLayoutForPlots (FormsPlot plot)
        {
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 1,
                Height = 400,
                AutoSize = true
            };

            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.Controls.Add(plot, 0, 0);

            return layout;
        }

        /// <summary>
        /// Updates the UI elements to reflect the selected sensor's values.
        /// </summary>
        /// <param name="selectedSensorId">The selected sensor ID.</param>
        private void UpdateSelectedValues (string selectedSensorId)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => UpdateSelectedValues(selectedSensorId)));
                return;
            }


            if (sensorSelection.TryGetValue(selectedSensorId, out var dto))
            {
                // Set current range options for the ComboBoxe based on the selected sensor's input type
                var inputTypeAsEnum = ConfigurationMapper.InputTypeOptions[dto.InputType];
                cbCurrMeasRange.Items.Clear();
                cbCurrMeasRange.Items.AddRange(ConfigurationMapper.CurrentRangeDisplayStrings[inputTypeAsEnum].Values.ToArray());

                var voltInputConfigAsEnum = ConfigurationMapper.VoltInputConfigOptions[dto.VoltInput];


                // Set ComboBox selections by string value
                cbCalibration.SelectedItem = dto.CalibratedSensor;
                cbInputType.SelectedItem = dto.InputType;
                cbVoltInConfig.SelectedItem = dto.VoltInput;
                cbCurrMeasRange.SelectedItem = dto.CurrRange;
                lblVoltMeasRange.Text = ConfigurationMapper.VoltMeasRangeOptions[inputTypeAsEnum][voltInputConfigAsEnum];
                cbPGAMode.SelectedItem = dto.PGAMode;
                cbPGAGain.SelectedItem = dto.PGAGain;
                tbSamplingRate.Text = dto.SamplingRate.ToString();
                tbPlotTime.Text = dto.MaxPlotTime.ToString("G") + " s";
                tbAveragingTime.Text = dto.AveragingTime.ToString("G") + " s";

                //Modified SamplingRate, is now per sensor
                tbSamplingRate.Text = dto.SamplingRate.ToString();

                if (dto.IsNulled)
                {
                    btnNull.Text = "NULL (ON)";
                    btnNull.FlatAppearance.BorderColor = Color.Green;
                }
                else
                {
                    btnNull.Text = "NULL (OFF)";
                    btnNull.FlatAppearance.BorderColor = SystemColors.ButtonShadow;
                }
                updateUi(); //update UI elements
            }
        }
        #endregion

        private void btnRenameSensorId_Click (object sender, EventArgs e)
        {
            if (!isEditingComboBox)
            {
                if (cbSensorId.SelectedIndex == -1)
                    return; // Nothing selected

                selectedSensorId = getSelectedSensorId();
                cbSensorId.DropDownStyle = ComboBoxStyle.DropDown;
                isEditingComboBox = true;
                setSelectedSensorId(selectedSensorId);
                cbSensorId.Focus();
                btnRenameSensor.Text = "Accept New Sensorname"; // Change button text to "Accept"
            }
            else
            {
                if (AcceptComboBoxEdit())
                {
                    isEditingComboBox = false;
                    btnRenameSensor.Text = "Rename Sensor"; // Change button text back to "Rename"
                }
                else
                    CleanUpComboBoxEdit();

            }
        }



        private void cbSensorId_KeyDown (object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter && isEditingComboBox && AcceptComboBoxEdit())
            {
                isEditingComboBox = false;
                e.Handled = true;
                e.SuppressKeyPress = true; // prevent system beep
            }
            else if (e.KeyCode == Keys.Escape && isEditingComboBox)
            {
                CleanUpComboBoxEdit();
            }
        }

        private void CleanUpComboBoxEdit ()
        {
            setSelectedSensorId(selectedSensorId);
            cbSensorId.DropDownStyle = ComboBoxStyle.DropDownList;
            isEditingComboBox = false;
            newSensorName = null; // Reset new sensor name
            btnRenameSensor.Text = "Rename Sensor"; // Change button text back to "Rename"
        }

        private bool AcceptComboBoxEdit ()
        {
            string newText = cbSensorId.Text.Trim();

            if (string.IsNullOrEmpty(newText) || string.IsNullOrEmpty(selectedSensorId))
                return false;

            lock (comboBoxLock)
            {
                // If the name is unchanged, do nothing
                if (string.Equals(newText, selectedSensorId.ToString(), StringComparison.Ordinal))
                {
                    cbSensorId.DropDownStyle = ComboBoxStyle.DropDownList;
                    selectedSensorId = null;
                    return false;
                }

                // Check for duplicates (case-insensitive), excluding the original item
                foreach (var item in cbSensorId.Items)
                {
                    string existing = item.ToString();
                    if (!string.Equals(existing, selectedSensorId, StringComparison.OrdinalIgnoreCase) &&
                        string.Equals(existing, newText, StringComparison.OrdinalIgnoreCase))
                    {
                        MessageBox.Show("This name already exists. Please choose a unique name.", "Duplicate Name",
                            MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return false;
                    }
                }
            }

            newSensorName = newText;
            updateSensorConfig();
            OnPlotEvent?.Invoke(this, new PlotEventArgs(
                PlotEventType.Edit,
                selectedSensorId,
                newSensorName
            ));

            CleanUpComboBoxEdit();
            return true;
        }

        private void tbPlotTime_Leave (object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(tbPlotTime.Text))
                resetMaxTime();
        }

        private void resetMaxTime ()
        {
            tbPlotTime.Text = sensorSelection[selectedSensorId].MaxPlotTime.ToString() + " s";
        }

        private void resetAveragingTime ()
        {
            tbAveragingTime.Text = sensorSelection[selectedSensorId].AveragingTime.ToString() + " s";
        }

        private void tbPlotTime_KeyDown (object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                double valueInSeconds;
                string error;
                if (TryParseTime(tbPlotTime.Text, out valueInSeconds, out error))
                {
                    updateSensorConfig();
                }
                else
                {
                    MessageBox.Show(error ?? "Invalid number");
                    resetMaxTime();
                }

                // Move focus to trigger Leave
                this.ActiveControl = null;
                e.Handled = true;
                e.SuppressKeyPress = true; // prevent system beep
            }
            else if (e.KeyCode == Keys.Escape)
            {
                // Cancel editing
                resetMaxTime();
                this.ActiveControl = null;
                e.Handled = true;
                e.SuppressKeyPress = true; // prevent system beep
            }
        }

        /// <summary>
        /// Validates and parses the plot time string into seconds.
        /// Accepts both ',' and '.' as decimal separators.
        /// </summary>
        private bool TryParseTime (string input, out double valueInSeconds, out string error)
        {
            valueInSeconds = 0;
            error = null;
            string trimmed = input?.Trim() ?? "";

            if (string.IsNullOrEmpty(trimmed))
            {
                error = "Input is empty.";
                return false;
            }

            // Remove unit suffix and trim
            if (trimmed.EndsWith("s", StringComparison.OrdinalIgnoreCase))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 1).Trim();
            }
            else if (trimmed.EndsWith("min", StringComparison.OrdinalIgnoreCase))
            {
                trimmed = trimmed.Substring(0, trimmed.Length - 3).Trim();
                // Accept both ',' and '.' as decimal separator
                trimmed = trimmed.Replace(',', '.');
                if (!double.TryParse(trimmed, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out valueInSeconds))
                {
                    error = "Invalid number for minutes.";
                    return false;
                }
                valueInSeconds *= 60;
                return true;
            }

            // Accept both ',' and '.' as decimal separator
            trimmed = trimmed.Replace(',', '.');
            if (!double.TryParse(trimmed, System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out valueInSeconds))
            {
                error = "Invalid number for seconds.";
                return false;
            }
            return true;
        }

        private void chbSaveToFolder_CheckedChanged (object sender, EventArgs e)
        {
            lblLogLocation.Text = cbSaveToFolder.Checked ? "Log Folder:" : "Log File";
            cbAutoFileNumbering.Text = cbSaveToFolder.Checked ? "Automatic Folder Numbering" : "Automatic File Numbering";

            // Only notify the logger to switch mode; logger will update the path and UI via OnLoggerConfigChanged
            LogCommandIssued?.Invoke(this, new LogCommandEventArgs(LogCommandType.LogInFolder, logInFolder: cbSaveToFolder.Checked));
        }

        private void tbLogFileName_KeyDown (object sender, KeyEventArgs e)
        {
            var textIsNullOrEmpty = string.IsNullOrEmpty(Path.GetFileNameWithoutExtension(lblSelectedDirectory.Text));
            string newFileName = null;
            if (textIsNullOrEmpty && e.KeyCode == Keys.Enter)
            {
                btOpenFileDialog_Click(sender, e); // Open file dialog if no directory is set
                e.Handled = true;
                e.SuppressKeyPress = true; // prevent system beep
                this.ActiveControl = null; // Unselect textbox
            }
            else if (textIsNullOrEmpty && e.KeyCode == Keys.Escape)
            {
                tbLogFileName.Text = string.Empty;
                e.Handled = true;
                e.SuppressKeyPress = true; // prevent system beep
                this.ActiveControl = null; // Unselect textbox
            }
            else
            {
                // Accept the new file name on Enter
                if (e.KeyCode == Keys.Enter)
                {
                    newFileName = tbLogFileName.Text.Trim();

                    // Only take the filename without any endings
                    newFileName = Path.GetFileNameWithoutExtension(newFileName);


                    if (!string.IsNullOrEmpty(newFileName))
                    {
                        // Fire event to update the log file name
                        LogCommandIssued?.Invoke(this, new LogCommandEventArgs(LogCommandType.UpdateBaseName, newFileName));
                    }
                    e.Handled = true;
                    e.SuppressKeyPress = true; // prevent system beep

                    this.ActiveControl = null; // Unselect textbox
                }
                else if (e.KeyCode == Keys.Escape)
                {
                    e.Handled = true;
                    e.SuppressKeyPress = true; // prevent system beep
                    this.ActiveControl = null; // Unselect textbox
                }
                else // Ignore other keys
                {
                    return;
                }
                // Fire event to update the log file name
            }
            LogCommandIssued?.Invoke(this, new LogCommandEventArgs(LogCommandType.UpdateBaseName, newFileName));
        }

        private void tbAveragingTime_KeyDown (object sender, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter)
            {
                double valueInSeconds;
                string error;
                if (TryParseTime(tbPlotTime.Text, out valueInSeconds, out error))
                {
                    updateSensorConfig();
                }
                else
                {
                    MessageBox.Show(error ?? "Invalid number");
                    resetAveragingTime();
                }

                // Move focus to trigger Leave
                this.ActiveControl = null;
                e.Handled = true;
                e.SuppressKeyPress = true; // prevent system beep
            }
            else if (e.KeyCode == Keys.Escape)
            {
                // Cancel editing
                resetAveragingTime();
                this.ActiveControl = null;
                e.Handled = true;
                e.SuppressKeyPress = true; // prevent system beep
            }
        }

        private void tbAveragingTime_Leave (object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(tbAveragingTime.Text))
                resetAveragingTime();
        }

        private void MainForm_FormClosed (object sender, FormClosedEventArgs e)
        {
            PowerSupplyCommandIssued?.Invoke(this, new PowerSupplyCommandEventArgs(PowerSupplyCommandType.Close)); // Ensure power supply is closed on exit
        }

        private void numericUpDown1_KeyDown (object sender, KeyEventArgs e)
        {
            // Suppress system sound and send command when enter was pressed
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true; // Prevent system beep
                e.Handled = true; // Mark the event as handled
                // Send the command to the power supply
                PowerSupplyCommandIssued?.Invoke(this, new PowerSupplyCommandEventArgs(
                    PowerSupplyCommandType.SetVoltage,
                    voltage: (double)numericUpDown1.Value));
            }
        }

        private void cbStopLoggingWithSequence_CheckedChanged (object sender, EventArgs e)
        {
            PowerSupplyCommandIssued?.Invoke(this, new PowerSupplyCommandEventArgs(
                               PowerSupplyCommandType.SetAutoDisableLogging,
                                              stopLoggingAfterSequence: cbStopLoggingWithSequence.Checked));
        }

        public void ShowTimeDeviation (string sensorId, double timeDeviation, double timeDeviationPercentage)
        {
            if (InvokeRequired)
            {
                Invoke(new Action<string, double, double>(ShowTimeDeviation), sensorId, timeDeviation, timeDeviationPercentage);
                return;
            }

            if (selectedSensorId != sensorId)
            {
                // Only update if the sensor is currently selected
                return;
            }
            // Update the time deviation label for the selected sensor
            lblTimeDeviation.Text = $"{timeDeviation:F2} s";
            lblTimeDeviationPercentage.Text = $"{timeDeviationPercentage:F2} %";

            if (timeDeviationPercentage > 0.1 || timeDeviationPercentage < -0.1)
            {
                lblTimeDeviationPercentage.ForeColor = Color.Red; // Highlight in red if deviation is significant
                lblTimeDeviation.ForeColor = Color.Red; // Highlight in red if deviation is significant
            }
            else
            {
                lblTimeDeviation.ForeColor = Color.Green; // Normal state
                lblTimeDeviationPercentage.ForeColor = Color.Green; // Normal state
            }
        }

        public void UpdateLoggerBusy (bool loggerBusy)
        {
            // Set internal state immediately
            isLoggerBusy = loggerBusy;

            if (InvokeRequired)
            {
                BeginInvoke(new Action<bool>(UpdateLoggerBusy), loggerBusy);
                return;
            }

            // Update UI controls on the UI thread
            btnOpenFileDialog.Text = isLoggerBusy ? "Logger BUSY" : "Browse";
            btnOpenFileDialog.BackColor = isLoggerBusy ? Color.Orange : SystemColors.Control;
        }


        private void MainForm_FormClosing (object sender, FormClosingEventArgs e)
        {
            if (isLoggerBusy)
            {
                DialogResult result = MessageBox.Show("The backgroundworker of the logger is still busy storing the logged data. Are you absolutely sure you want to close the window before the process finishes?", "Warning", MessageBoxButtons.OKCancel, MessageBoxIcon.Warning);
                if (result == DialogResult.Cancel)
                {
                    e.Cancel = true;
                }
            }
        }
    }

    public class SensorDisplayEntry
    {
        public string SensorId { get; }
        public string SensorName { get; set; }

        public SensorDisplayEntry (string id, string name)
        {
            SensorId = id;
            SensorName = name;
        }

        public override string ToString ()
        {
            return SensorName; // What gets shown in the ComboBox
        }
    }
}
