using ZedGraph;

namespace pA_Sensor.View
{
    partial class MainForm
    {
        /// <summary>
        /// Erforderliche Designervariable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Verwendete Ressourcen bereinigen.
        /// </summary>
        /// <param name="disposing">True, wenn verwaltete Ressourcen gelöscht werden sollen; andernfalls False.</param>
        protected override void Dispose (bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Vom Windows Form-Designer generierter Code
        /// <summary>
        /// Erforderliche Methode für die Designerunterstützung.
        /// Der Inhalt der Methode darf nicht mit dem Code-Editor geändert werden.
        /// </summary>
        private void InitializeComponent ()
        {
            this.components = new System.ComponentModel.Container();
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            this.btnLoggingControl = new System.Windows.Forms.Button();
            this.tbLogFileName = new System.Windows.Forms.TextBox();
            this.saveFileDialog = new System.Windows.Forms.SaveFileDialog();
            this.lblLogLocation = new System.Windows.Forms.Label();
            this.cbAutoFileNumbering = new System.Windows.Forms.CheckBox();
            this.lblLogFormat = new System.Windows.Forms.Label();
            this.cbLogFileFormat = new System.Windows.Forms.ComboBox();
            this.btnOpenFileDialog = new System.Windows.Forms.Button();
            this.lblSelectedDirectoryText = new System.Windows.Forms.Label();
            this.lblSelectedDirectory = new System.Windows.Forms.Label();
            this.openFileDialog = new System.Windows.Forms.OpenFileDialog();
            this.tabControl = new System.Windows.Forms.TabControl();
            this.tabPageConfig = new System.Windows.Forms.TabPage();
            this.scConfigTab = new System.Windows.Forms.SplitContainer();
            this.lblTimeDeviationPercentage = new System.Windows.Forms.Label();
            this.lblTimeDeviationPercentageText = new System.Windows.Forms.Label();
            this.lblTimeDeviation = new System.Windows.Forms.Label();
            this.lblTimeDeviationText = new System.Windows.Forms.Label();
            this.btnRenameSensor = new System.Windows.Forms.Button();
            this.tbSamplingRate = new System.Windows.Forms.TextBox();
            this.label4 = new System.Windows.Forms.Label();
            this.cbSensorId = new System.Windows.Forms.ComboBox();
            this.btnNull = new System.Windows.Forms.Button();
            this.lblInvalidVoltage = new System.Windows.Forms.Label();
            this.lblInvalidCurrent = new System.Windows.Forms.Label();
            this.lblInvalidVoltageText = new System.Windows.Forms.Label();
            this.lblInvalidCurrentText = new System.Windows.Forms.Label();
            this.tbAveragingTime = new System.Windows.Forms.TextBox();
            this.tbPlotTime = new System.Windows.Forms.TextBox();
            this.lblPlotTime = new System.Windows.Forms.Label();
            this.lblAveragingTime = new System.Windows.Forms.Label();
            this.cbVoltInConfig = new System.Windows.Forms.ComboBox();
            this.lblVoltMeasRangeText = new System.Windows.Forms.Label();
            this.lblVoltInConfig = new System.Windows.Forms.Label();
            this.cbCurrMeasRange = new System.Windows.Forms.ComboBox();
            this.lblVoltMeasRange = new System.Windows.Forms.Label();
            this.lblCalibration = new System.Windows.Forms.Label();
            this.cbPGAGain = new System.Windows.Forms.ComboBox();
            this.cbCalibration = new System.Windows.Forms.ComboBox();
            this.lblSamplingRate = new System.Windows.Forms.Label();
            this.lblPGAGain = new System.Windows.Forms.Label();
            this.lblCurrMeter = new System.Windows.Forms.Label();
            this.lblVoltMeter = new System.Windows.Forms.Label();
            this.lbPGAMode = new System.Windows.Forms.Label();
            this.lblCurrMeterText = new System.Windows.Forms.Label();
            this.cbPGAMode = new System.Windows.Forms.ComboBox();
            this.lblVoltMeterText = new System.Windows.Forms.Label();
            this.lblCurrMeasRange = new System.Windows.Forms.Label();
            this.lblInputType = new System.Windows.Forms.Label();
            this.cbInputType = new System.Windows.Forms.ComboBox();
            this.tabPageResults = new System.Windows.Forms.TabPage();
            this.panelResultsPlots = new System.Windows.Forms.Panel();
            this.tabPagePowerSupply = new System.Windows.Forms.TabPage();
            this.scPowerSupply = new System.Windows.Forms.SplitContainer();
            this.cbPowerSupplyEnabled = new System.Windows.Forms.CheckBox();
            this.cbStopLoggingWithSequence = new System.Windows.Forms.CheckBox();
            this.cbStartLoggingWithSequence = new System.Windows.Forms.CheckBox();
            this.txtStatus = new System.Windows.Forms.TextBox();
            this.label3 = new System.Windows.Forms.Label();
            this.label7 = new System.Windows.Forms.Label();
            this.label2 = new System.Windows.Forms.Label();
            this.txtRead = new System.Windows.Forms.TextBox();
            this.lblElapsedTime = new System.Windows.Forms.Label();
            this.lblTimer = new System.Windows.Forms.Label();
            this.label6 = new System.Windows.Forms.Label();
            this.btnClear = new System.Windows.Forms.Button();
            this.btnRemote = new System.Windows.Forms.Button();
            this.btnStart = new System.Windows.Forms.Button();
            this.label1 = new System.Windows.Forms.Label();
            this.btnDisable = new System.Windows.Forms.Button();
            this.numericUpDown1 = new System.Windows.Forms.NumericUpDown();
            this.btnLoad = new System.Windows.Forms.Button();
            this.tbxExpl = new System.Windows.Forms.TextBox();
            this.scPowerSupplyDisplay = new System.Windows.Forms.SplitContainer();
            this.scPowerSupplyValues = new System.Windows.Forms.SplitContainer();
            this.lblDebug = new System.Windows.Forms.Label();
            this.dataGridView = new System.Windows.Forms.DataGridView();
            this.listBoxValues = new System.Windows.Forms.ListBox();
            this.cbSaveToFolder = new System.Windows.Forms.CheckBox();
            this.btnResetAllMeasurements = new System.Windows.Forms.Button();
            this.scGeneralConfig = new System.Windows.Forms.SplitContainer();
            this.tbBaudRate = new System.Windows.Forms.TextBox();
            this.label12 = new System.Windows.Forms.Label();
            this.btnRefreshPorts = new System.Windows.Forms.Button();
            this.cbConnectedPorts = new System.Windows.Forms.ComboBox();
            this.lblConnectedPorts = new System.Windows.Forms.Label();
            this.cbAvailablePorts = new System.Windows.Forms.ComboBox();
            this.lblSerialBuffer = new System.Windows.Forms.Label();
            this.pbBuffer = new System.Windows.Forms.ProgressBar();
            this.lblTcpDataRate = new System.Windows.Forms.Label();
            this.lblTcpSampleRate = new System.Windows.Forms.Label();
            this.cbHidePlots = new System.Windows.Forms.CheckBox();
            this.btnInfo = new System.Windows.Forms.Button();
            this.lvlAvailablePorts = new System.Windows.Forms.Label();
            this.btnAddConnection = new System.Windows.Forms.Button();
            this.scLogAndReset = new System.Windows.Forms.SplitContainer();
            this.scWindow = new System.Windows.Forms.SplitContainer();
            this.bufferUpdateTimer = new System.Windows.Forms.Timer(this.components);
            this.toolTip = new System.Windows.Forms.ToolTip(this.components);
            this.tabControl.SuspendLayout();
            this.tabPageConfig.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scConfigTab)).BeginInit();
            this.scConfigTab.Panel1.SuspendLayout();
            this.scConfigTab.SuspendLayout();
            this.tabPageResults.SuspendLayout();
            this.tabPagePowerSupply.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scPowerSupply)).BeginInit();
            this.scPowerSupply.Panel1.SuspendLayout();
            this.scPowerSupply.Panel2.SuspendLayout();
            this.scPowerSupply.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDown1)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.scPowerSupplyDisplay)).BeginInit();
            this.scPowerSupplyDisplay.Panel1.SuspendLayout();
            this.scPowerSupplyDisplay.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scPowerSupplyValues)).BeginInit();
            this.scPowerSupplyValues.Panel1.SuspendLayout();
            this.scPowerSupplyValues.Panel2.SuspendLayout();
            this.scPowerSupplyValues.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.scGeneralConfig)).BeginInit();
            this.scGeneralConfig.Panel1.SuspendLayout();
            this.scGeneralConfig.Panel2.SuspendLayout();
            this.scGeneralConfig.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scLogAndReset)).BeginInit();
            this.scLogAndReset.Panel1.SuspendLayout();
            this.scLogAndReset.Panel2.SuspendLayout();
            this.scLogAndReset.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scWindow)).BeginInit();
            this.scWindow.Panel1.SuspendLayout();
            this.scWindow.Panel2.SuspendLayout();
            this.scWindow.SuspendLayout();
            this.SuspendLayout();
            // 
            // btnLoggingControl
            // 
            this.btnLoggingControl.Location = new System.Drawing.Point(344, 4);
            this.btnLoggingControl.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnLoggingControl.Name = "btnLoggingControl";
            this.btnLoggingControl.Size = new System.Drawing.Size(99, 42);
            this.btnLoggingControl.TabIndex = 1;
            this.btnLoggingControl.Text = "Start Logging";
            this.btnLoggingControl.UseVisualStyleBackColor = true;
            this.btnLoggingControl.Click += new System.EventHandler(this.button_LoggingControl_Click);
            // 
            // tbLogFileName
            // 
            this.tbLogFileName.Location = new System.Drawing.Point(12, 74);
            this.tbLogFileName.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.tbLogFileName.Name = "tbLogFileName";
            this.tbLogFileName.Size = new System.Drawing.Size(327, 22);
            this.tbLogFileName.TabIndex = 2;
            this.tbLogFileName.KeyDown += new System.Windows.Forms.KeyEventHandler(this.tbLogFileName_KeyDown);
            // 
            // lblLogLocation
            // 
            this.lblLogLocation.AllowDrop = true;
            this.lblLogLocation.AutoSize = true;
            this.lblLogLocation.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblLogLocation.Location = new System.Drawing.Point(8, 54);
            this.lblLogLocation.Name = "lblLogLocation";
            this.lblLogLocation.Size = new System.Drawing.Size(71, 17);
            this.lblLogLocation.TabIndex = 3;
            this.lblLogLocation.Text = "Log File:";
            // 
            // cbAutoFileNumbering
            // 
            this.cbAutoFileNumbering.AutoSize = true;
            this.cbAutoFileNumbering.Location = new System.Drawing.Point(12, 106);
            this.cbAutoFileNumbering.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.cbAutoFileNumbering.Name = "cbAutoFileNumbering";
            this.cbAutoFileNumbering.Size = new System.Drawing.Size(182, 20);
            this.cbAutoFileNumbering.TabIndex = 8;
            this.cbAutoFileNumbering.Text = "Automatic File Numbering";
            this.cbAutoFileNumbering.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.cbAutoFileNumbering.UseVisualStyleBackColor = true;
            this.cbAutoFileNumbering.CheckedChanged += new System.EventHandler(this.cbAutoFileNumbering_CheckedChanged);
            // 
            // lblLogFormat
            // 
            this.lblLogFormat.AutoSize = true;
            this.lblLogFormat.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblLogFormat.Location = new System.Drawing.Point(203, 107);
            this.lblLogFormat.Name = "lblLogFormat";
            this.lblLogFormat.Size = new System.Drawing.Size(95, 17);
            this.lblLogFormat.TabIndex = 12;
            this.lblLogFormat.Text = "Log Format:";
            // 
            // cbLogFileFormat
            // 
            this.cbLogFileFormat.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbLogFileFormat.FormattingEnabled = true;
            this.cbLogFileFormat.Items.AddRange(new object[] {
            "CSV",
            "Binary"});
            this.cbLogFileFormat.Location = new System.Drawing.Point(295, 104);
            this.cbLogFileFormat.Name = "cbLogFileFormat";
            this.cbLogFileFormat.Size = new System.Drawing.Size(82, 24);
            this.cbLogFileFormat.TabIndex = 13;
            this.cbLogFileFormat.SelectedIndexChanged += new System.EventHandler(this.cbLogFileFormat_SelectedIndexChanged);
            // 
            // btnOpenFileDialog
            // 
            this.btnOpenFileDialog.Location = new System.Drawing.Point(344, 54);
            this.btnOpenFileDialog.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnOpenFileDialog.Name = "btnOpenFileDialog";
            this.btnOpenFileDialog.Size = new System.Drawing.Size(99, 42);
            this.btnOpenFileDialog.TabIndex = 9;
            this.btnOpenFileDialog.Text = "Browse";
            this.btnOpenFileDialog.UseVisualStyleBackColor = true;
            this.btnOpenFileDialog.Click += new System.EventHandler(this.btOpenFileDialog_Click);
            // 
            // lblSelectedDirectoryText
            // 
            this.lblSelectedDirectoryText.AutoSize = true;
            this.lblSelectedDirectoryText.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Italic, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblSelectedDirectoryText.Location = new System.Drawing.Point(8, 4);
            this.lblSelectedDirectoryText.Name = "lblSelectedDirectoryText";
            this.lblSelectedDirectoryText.Size = new System.Drawing.Size(128, 17);
            this.lblSelectedDirectoryText.TabIndex = 10;
            this.lblSelectedDirectoryText.Text = "Selected Directory:";
            // 
            // lblSelectedDirectory
            // 
            this.lblSelectedDirectory.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.lblSelectedDirectory.Location = new System.Drawing.Point(12, 27);
            this.lblSelectedDirectory.MaximumSize = new System.Drawing.Size(328, 18);
            this.lblSelectedDirectory.Name = "lblSelectedDirectory";
            this.lblSelectedDirectory.RightToLeft = System.Windows.Forms.RightToLeft.No;
            this.lblSelectedDirectory.Size = new System.Drawing.Size(328, 18);
            this.lblSelectedDirectory.TabIndex = 11;
            this.lblSelectedDirectory.Text = "selDirectory";
            // 
            // openFileDialog
            // 
            this.openFileDialog.FileName = "openFileDialog";
            // 
            // tabControl
            // 
            this.tabControl.Controls.Add(this.tabPageConfig);
            this.tabControl.Controls.Add(this.tabPageResults);
            this.tabControl.Controls.Add(this.tabPagePowerSupply);
            this.tabControl.Dock = System.Windows.Forms.DockStyle.Fill;
            this.tabControl.Location = new System.Drawing.Point(0, 0);
            this.tabControl.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.tabControl.Name = "tabControl";
            this.tabControl.SelectedIndex = 0;
            this.tabControl.Size = new System.Drawing.Size(1724, 778);
            this.tabControl.TabIndex = 43;
            this.tabControl.SelectedIndexChanged += new System.EventHandler(this.tabControl_SelectedIndexChanged);
            // 
            // tabPageConfig
            // 
            this.tabPageConfig.Controls.Add(this.scConfigTab);
            this.tabPageConfig.Location = new System.Drawing.Point(4, 25);
            this.tabPageConfig.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.tabPageConfig.Name = "tabPageConfig";
            this.tabPageConfig.Padding = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.tabPageConfig.Size = new System.Drawing.Size(1716, 749);
            this.tabPageConfig.TabIndex = 0;
            this.tabPageConfig.Text = "Configuration";
            this.tabPageConfig.UseVisualStyleBackColor = true;
            // 
            // scConfigTab
            // 
            this.scConfigTab.Dock = System.Windows.Forms.DockStyle.Fill;
            this.scConfigTab.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            this.scConfigTab.Location = new System.Drawing.Point(3, 4);
            this.scConfigTab.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.scConfigTab.Name = "scConfigTab";
            // 
            // scConfigTab.Panel1
            // 
            this.scConfigTab.Panel1.AutoScroll = true;
            this.scConfigTab.Panel1.Controls.Add(this.lblTimeDeviationPercentage);
            this.scConfigTab.Panel1.Controls.Add(this.lblTimeDeviationPercentageText);
            this.scConfigTab.Panel1.Controls.Add(this.lblTimeDeviation);
            this.scConfigTab.Panel1.Controls.Add(this.lblTimeDeviationText);
            this.scConfigTab.Panel1.Controls.Add(this.btnRenameSensor);
            this.scConfigTab.Panel1.Controls.Add(this.tbSamplingRate);
            this.scConfigTab.Panel1.Controls.Add(this.label4);
            this.scConfigTab.Panel1.Controls.Add(this.cbSensorId);
            this.scConfigTab.Panel1.Controls.Add(this.btnNull);
            this.scConfigTab.Panel1.Controls.Add(this.lblInvalidVoltage);
            this.scConfigTab.Panel1.Controls.Add(this.lblInvalidCurrent);
            this.scConfigTab.Panel1.Controls.Add(this.lblInvalidVoltageText);
            this.scConfigTab.Panel1.Controls.Add(this.lblInvalidCurrentText);
            this.scConfigTab.Panel1.Controls.Add(this.tbAveragingTime);
            this.scConfigTab.Panel1.Controls.Add(this.tbPlotTime);
            this.scConfigTab.Panel1.Controls.Add(this.lblPlotTime);
            this.scConfigTab.Panel1.Controls.Add(this.lblAveragingTime);
            this.scConfigTab.Panel1.Controls.Add(this.cbVoltInConfig);
            this.scConfigTab.Panel1.Controls.Add(this.lblVoltMeasRangeText);
            this.scConfigTab.Panel1.Controls.Add(this.lblVoltInConfig);
            this.scConfigTab.Panel1.Controls.Add(this.cbCurrMeasRange);
            this.scConfigTab.Panel1.Controls.Add(this.lblVoltMeasRange);
            this.scConfigTab.Panel1.Controls.Add(this.lblCalibration);
            this.scConfigTab.Panel1.Controls.Add(this.cbPGAGain);
            this.scConfigTab.Panel1.Controls.Add(this.cbCalibration);
            this.scConfigTab.Panel1.Controls.Add(this.lblSamplingRate);
            this.scConfigTab.Panel1.Controls.Add(this.lblPGAGain);
            this.scConfigTab.Panel1.Controls.Add(this.lblCurrMeter);
            this.scConfigTab.Panel1.Controls.Add(this.lblVoltMeter);
            this.scConfigTab.Panel1.Controls.Add(this.lbPGAMode);
            this.scConfigTab.Panel1.Controls.Add(this.lblCurrMeterText);
            this.scConfigTab.Panel1.Controls.Add(this.cbPGAMode);
            this.scConfigTab.Panel1.Controls.Add(this.lblVoltMeterText);
            this.scConfigTab.Panel1.Controls.Add(this.lblCurrMeasRange);
            this.scConfigTab.Panel1.Controls.Add(this.lblInputType);
            this.scConfigTab.Panel1.Controls.Add(this.cbInputType);
            this.scConfigTab.Size = new System.Drawing.Size(1710, 741);
            this.scConfigTab.SplitterDistance = 374;
            this.scConfigTab.SplitterWidth = 3;
            this.scConfigTab.TabIndex = 0;
            // 
            // lblTimeDeviationPercentage
            // 
            this.lblTimeDeviationPercentage.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.lblTimeDeviationPercentage.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblTimeDeviationPercentage.Location = new System.Drawing.Point(327, 548);
            this.lblTimeDeviationPercentage.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.lblTimeDeviationPercentage.Name = "lblTimeDeviationPercentage";
            this.lblTimeDeviationPercentage.Size = new System.Drawing.Size(136, 25);
            this.lblTimeDeviationPercentage.TabIndex = 60;
            this.lblTimeDeviationPercentage.Text = "0.000000";
            this.lblTimeDeviationPercentage.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // lblTimeDeviationPercentageText
            // 
            this.lblTimeDeviationPercentageText.AutoSize = true;
            this.lblTimeDeviationPercentageText.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblTimeDeviationPercentageText.Location = new System.Drawing.Point(0, 548);
            this.lblTimeDeviationPercentageText.Name = "lblTimeDeviationPercentageText";
            this.lblTimeDeviationPercentageText.Size = new System.Drawing.Size(179, 17);
            this.lblTimeDeviationPercentageText.TabIndex = 59;
            this.lblTimeDeviationPercentageText.Text = "Time Deviation Percentage";
            // 
            // lblTimeDeviation
            // 
            this.lblTimeDeviation.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.lblTimeDeviation.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblTimeDeviation.Location = new System.Drawing.Point(327, 516);
            this.lblTimeDeviation.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.lblTimeDeviation.Name = "lblTimeDeviation";
            this.lblTimeDeviation.Size = new System.Drawing.Size(136, 25);
            this.lblTimeDeviation.TabIndex = 58;
            this.lblTimeDeviation.Text = "0.000000";
            this.lblTimeDeviation.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // lblTimeDeviationText
            // 
            this.lblTimeDeviationText.AutoSize = true;
            this.lblTimeDeviationText.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblTimeDeviationText.Location = new System.Drawing.Point(0, 516);
            this.lblTimeDeviationText.Name = "lblTimeDeviationText";
            this.lblTimeDeviationText.Size = new System.Drawing.Size(102, 17);
            this.lblTimeDeviationText.TabIndex = 57;
            this.lblTimeDeviationText.Text = "Time Deviation";
            // 
            // btnRenameSensor
            // 
            this.btnRenameSensor.BackColor = System.Drawing.SystemColors.ControlLight;
            this.btnRenameSensor.FlatAppearance.BorderColor = System.Drawing.SystemColors.ButtonShadow;
            this.btnRenameSensor.FlatAppearance.MouseOverBackColor = System.Drawing.SystemColors.GradientInactiveCaption;
            this.btnRenameSensor.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnRenameSensor.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnRenameSensor.Location = new System.Drawing.Point(7, 57);
            this.btnRenameSensor.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnRenameSensor.Name = "btnRenameSensor";
            this.btnRenameSensor.Size = new System.Drawing.Size(456, 44);
            this.btnRenameSensor.TabIndex = 47;
            this.btnRenameSensor.Text = "Rename Sensor";
            this.btnRenameSensor.UseVisualStyleBackColor = false;
            this.btnRenameSensor.Click += new System.EventHandler(this.btnRenameSensorId_Click);
            // 
            // tbSamplingRate
            // 
            this.tbSamplingRate.Location = new System.Drawing.Point(327, 108);
            this.tbSamplingRate.Margin = new System.Windows.Forms.Padding(4);
            this.tbSamplingRate.Name = "tbSamplingRate";
            this.tbSamplingRate.Size = new System.Drawing.Size(135, 22);
            this.tbSamplingRate.TabIndex = 56;
            this.tbSamplingRate.KeyDown += new System.Windows.Forms.KeyEventHandler(this.tbSamplingRate_KeyDown);
            // 
            // label4
            // 
            this.label4.AutoSize = true;
            this.label4.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label4.Location = new System.Drawing.Point(7, 7);
            this.label4.Name = "label4";
            this.label4.Size = new System.Drawing.Size(240, 17);
            this.label4.TabIndex = 12;
            this.label4.Text = "Individual Sensor Configuration:";
            // 
            // cbSensorId
            // 
            this.cbSensorId.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbSensorId.FormattingEnabled = true;
            this.cbSensorId.Location = new System.Drawing.Point(7, 27);
            this.cbSensorId.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.cbSensorId.Name = "cbSensorId";
            this.cbSensorId.RightToLeft = System.Windows.Forms.RightToLeft.Yes;
            this.cbSensorId.Size = new System.Drawing.Size(455, 24);
            this.cbSensorId.TabIndex = 43;
            this.cbSensorId.SelectedIndexChanged += new System.EventHandler(this.cbSensorId_SelectedIndexChanged);
            this.cbSensorId.KeyDown += new System.Windows.Forms.KeyEventHandler(this.cbSensorId_KeyDown);
            // 
            // btnNull
            // 
            this.btnNull.BackColor = System.Drawing.SystemColors.ControlLight;
            this.btnNull.FlatAppearance.BorderColor = System.Drawing.SystemColors.ButtonShadow;
            this.btnNull.FlatAppearance.MouseOverBackColor = System.Drawing.SystemColors.GradientInactiveCaption;
            this.btnNull.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this.btnNull.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.btnNull.Location = new System.Drawing.Point(7, 644);
            this.btnNull.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnNull.Name = "btnNull";
            this.btnNull.Size = new System.Drawing.Size(456, 44);
            this.btnNull.TabIndex = 39;
            this.btnNull.Text = "Null";
            this.btnNull.UseVisualStyleBackColor = false;
            this.btnNull.Click += new System.EventHandler(this.btnNull_Click);
            // 
            // lblInvalidVoltage
            // 
            this.lblInvalidVoltage.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.lblInvalidVoltage.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblInvalidVoltage.Location = new System.Drawing.Point(327, 612);
            this.lblInvalidVoltage.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.lblInvalidVoltage.Name = "lblInvalidVoltage";
            this.lblInvalidVoltage.Size = new System.Drawing.Size(136, 25);
            this.lblInvalidVoltage.TabIndex = 55;
            this.lblInvalidVoltage.Text = "0.000000";
            this.lblInvalidVoltage.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // lblInvalidCurrent
            // 
            this.lblInvalidCurrent.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.lblInvalidCurrent.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblInvalidCurrent.Location = new System.Drawing.Point(327, 580);
            this.lblInvalidCurrent.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.lblInvalidCurrent.Name = "lblInvalidCurrent";
            this.lblInvalidCurrent.Size = new System.Drawing.Size(136, 25);
            this.lblInvalidCurrent.TabIndex = 54;
            this.lblInvalidCurrent.Text = "0.000000";
            this.lblInvalidCurrent.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // lblInvalidVoltageText
            // 
            this.lblInvalidVoltageText.AutoSize = true;
            this.lblInvalidVoltageText.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblInvalidVoltageText.Location = new System.Drawing.Point(0, 612);
            this.lblInvalidVoltageText.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.lblInvalidVoltageText.Name = "lblInvalidVoltageText";
            this.lblInvalidVoltageText.Size = new System.Drawing.Size(138, 17);
            this.lblInvalidVoltageText.TabIndex = 53;
            this.lblInvalidVoltageText.Text = "Invalid Voltage Data:";
            // 
            // lblInvalidCurrentText
            // 
            this.lblInvalidCurrentText.AutoSize = true;
            this.lblInvalidCurrentText.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblInvalidCurrentText.Location = new System.Drawing.Point(0, 580);
            this.lblInvalidCurrentText.Name = "lblInvalidCurrentText";
            this.lblInvalidCurrentText.Size = new System.Drawing.Size(137, 17);
            this.lblInvalidCurrentText.TabIndex = 52;
            this.lblInvalidCurrentText.Text = "Invalid Current Data:";
            // 
            // tbAveragingTime
            // 
            this.tbAveragingTime.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.tbAveragingTime.Location = new System.Drawing.Point(327, 412);
            this.tbAveragingTime.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.tbAveragingTime.Name = "tbAveragingTime";
            this.tbAveragingTime.Size = new System.Drawing.Size(135, 30);
            this.tbAveragingTime.TabIndex = 51;
            this.tbAveragingTime.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.tbAveragingTime.KeyDown += new System.Windows.Forms.KeyEventHandler(this.tbAveragingTime_KeyDown);
            this.tbAveragingTime.Leave += new System.EventHandler(this.tbAveragingTime_Leave);
            // 
            // tbPlotTime
            // 
            this.tbPlotTime.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.tbPlotTime.Location = new System.Drawing.Point(327, 373);
            this.tbPlotTime.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.tbPlotTime.Name = "tbPlotTime";
            this.tbPlotTime.Size = new System.Drawing.Size(135, 30);
            this.tbPlotTime.TabIndex = 50;
            this.tbPlotTime.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            this.tbPlotTime.KeyDown += new System.Windows.Forms.KeyEventHandler(this.tbPlotTime_KeyDown);
            this.tbPlotTime.Leave += new System.EventHandler(this.tbPlotTime_Leave);
            // 
            // lblPlotTime
            // 
            this.lblPlotTime.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblPlotTime.Location = new System.Drawing.Point(0, 373);
            this.lblPlotTime.Name = "lblPlotTime";
            this.lblPlotTime.Size = new System.Drawing.Size(136, 17);
            this.lblPlotTime.TabIndex = 49;
            this.lblPlotTime.Text = "Maximum Plot Time:";
            // 
            // lblAveragingTime
            // 
            this.lblAveragingTime.AutoSize = true;
            this.lblAveragingTime.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblAveragingTime.Location = new System.Drawing.Point(0, 412);
            this.lblAveragingTime.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.lblAveragingTime.Name = "lblAveragingTime";
            this.lblAveragingTime.Size = new System.Drawing.Size(111, 17);
            this.lblAveragingTime.TabIndex = 46;
            this.lblAveragingTime.Text = "Averaging Time:";
            this.lblAveragingTime.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // cbVoltInConfig
            // 
            this.cbVoltInConfig.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbVoltInConfig.FormattingEnabled = true;
            this.cbVoltInConfig.Location = new System.Drawing.Point(327, 305);
            this.cbVoltInConfig.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.cbVoltInConfig.Name = "cbVoltInConfig";
            this.cbVoltInConfig.Size = new System.Drawing.Size(135, 24);
            this.cbVoltInConfig.TabIndex = 22;
            this.cbVoltInConfig.SelectionChangeCommitted += new System.EventHandler(this.cbVoltInConfig_SelectionChangeCommitted);
            // 
            // lblVoltMeasRangeText
            // 
            this.lblVoltMeasRangeText.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblVoltMeasRangeText.Location = new System.Drawing.Point(0, 341);
            this.lblVoltMeasRangeText.Name = "lblVoltMeasRangeText";
            this.lblVoltMeasRangeText.Size = new System.Drawing.Size(200, 18);
            this.lblVoltMeasRangeText.TabIndex = 0;
            this.lblVoltMeasRangeText.Text = "Voltage Measurement Range:";
            // 
            // lblVoltInConfig
            // 
            this.lblVoltInConfig.AutoSize = true;
            this.lblVoltInConfig.Location = new System.Drawing.Point(0, 309);
            this.lblVoltInConfig.Name = "lblVoltInConfig";
            this.lblVoltInConfig.Size = new System.Drawing.Size(169, 16);
            this.lblVoltInConfig.TabIndex = 21;
            this.lblVoltInConfig.Text = "Voltage Input Configuration:";
            // 
            // cbCurrMeasRange
            // 
            this.cbCurrMeasRange.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbCurrMeasRange.FormattingEnabled = true;
            this.cbCurrMeasRange.Location = new System.Drawing.Point(327, 207);
            this.cbCurrMeasRange.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.cbCurrMeasRange.Name = "cbCurrMeasRange";
            this.cbCurrMeasRange.Size = new System.Drawing.Size(135, 24);
            this.cbCurrMeasRange.TabIndex = 16;
            this.cbCurrMeasRange.SelectionChangeCommitted += new System.EventHandler(this.cbMeasRange_SelectionChangeCommitted);
            // 
            // lblVoltMeasRange
            // 
            this.lblVoltMeasRange.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.lblVoltMeasRange.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.lblVoltMeasRange.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblVoltMeasRange.ImageAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.lblVoltMeasRange.Location = new System.Drawing.Point(582, 338);
            this.lblVoltMeasRange.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.lblVoltMeasRange.Name = "lblVoltMeasRange";
            this.lblVoltMeasRange.RightToLeft = System.Windows.Forms.RightToLeft.No;
            this.lblVoltMeasRange.Size = new System.Drawing.Size(136, 27);
            this.lblVoltMeasRange.TabIndex = 23;
            this.lblVoltMeasRange.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // lblCalibration
            // 
            this.lblCalibration.AutoSize = true;
            this.lblCalibration.Location = new System.Drawing.Point(0, 144);
            this.lblCalibration.Name = "lblCalibration";
            this.lblCalibration.Size = new System.Drawing.Size(74, 16);
            this.lblCalibration.TabIndex = 41;
            this.lblCalibration.Text = "Calibration:";
            // 
            // cbPGAGain
            // 
            this.cbPGAGain.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbPGAGain.FormattingEnabled = true;
            this.cbPGAGain.Location = new System.Drawing.Point(327, 272);
            this.cbPGAGain.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.cbPGAGain.Name = "cbPGAGain";
            this.cbPGAGain.Size = new System.Drawing.Size(135, 24);
            this.cbPGAGain.TabIndex = 20;
            this.cbPGAGain.SelectionChangeCommitted += new System.EventHandler(this.cbPGAGain_SelectionChangeCommitted);
            // 
            // cbCalibration
            // 
            this.cbCalibration.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbCalibration.FormattingEnabled = true;
            this.cbCalibration.Location = new System.Drawing.Point(327, 140);
            this.cbCalibration.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.cbCalibration.Name = "cbCalibration";
            this.cbCalibration.Size = new System.Drawing.Size(135, 24);
            this.cbCalibration.TabIndex = 40;
            this.cbCalibration.SelectionChangeCommitted += new System.EventHandler(this.cbCalibration_SelectionChangeCommitted);
            // 
            // lblSamplingRate
            // 
            this.lblSamplingRate.AutoSize = true;
            this.lblSamplingRate.Location = new System.Drawing.Point(0, 112);
            this.lblSamplingRate.Name = "lblSamplingRate";
            this.lblSamplingRate.Size = new System.Drawing.Size(99, 16);
            this.lblSamplingRate.TabIndex = 24;
            this.lblSamplingRate.Text = "Sampling Rate:";
            // 
            // lblPGAGain
            // 
            this.lblPGAGain.AutoSize = true;
            this.lblPGAGain.Location = new System.Drawing.Point(0, 276);
            this.lblPGAGain.Name = "lblPGAGain";
            this.lblPGAGain.Size = new System.Drawing.Size(69, 16);
            this.lblPGAGain.TabIndex = 19;
            this.lblPGAGain.Text = "PGA Gain:";
            // 
            // lblCurrMeter
            // 
            this.lblCurrMeter.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.lblCurrMeter.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCurrMeter.Location = new System.Drawing.Point(327, 452);
            this.lblCurrMeter.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.lblCurrMeter.Name = "lblCurrMeter";
            this.lblCurrMeter.Size = new System.Drawing.Size(136, 25);
            this.lblCurrMeter.TabIndex = 36;
            this.lblCurrMeter.Text = "0.000000";
            this.lblCurrMeter.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // lblVoltMeter
            // 
            this.lblVoltMeter.BorderStyle = System.Windows.Forms.BorderStyle.Fixed3D;
            this.lblVoltMeter.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblVoltMeter.Location = new System.Drawing.Point(327, 484);
            this.lblVoltMeter.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.lblVoltMeter.Name = "lblVoltMeter";
            this.lblVoltMeter.Size = new System.Drawing.Size(136, 25);
            this.lblVoltMeter.TabIndex = 35;
            this.lblVoltMeter.Text = "0.000000";
            this.lblVoltMeter.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            // 
            // lbPGAMode
            // 
            this.lbPGAMode.AutoSize = true;
            this.lbPGAMode.Location = new System.Drawing.Point(0, 244);
            this.lbPGAMode.Name = "lbPGAMode";
            this.lbPGAMode.Size = new System.Drawing.Size(76, 16);
            this.lbPGAMode.TabIndex = 18;
            this.lbPGAMode.Text = "PGA Mode:";
            // 
            // lblCurrMeterText
            // 
            this.lblCurrMeterText.AutoSize = true;
            this.lblCurrMeterText.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblCurrMeterText.Location = new System.Drawing.Point(0, 452);
            this.lblCurrMeterText.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.lblCurrMeterText.Name = "lblCurrMeterText";
            this.lblCurrMeterText.Size = new System.Drawing.Size(116, 17);
            this.lblCurrMeterText.TabIndex = 34;
            this.lblCurrMeterText.Text = "Average Current:";
            // 
            // cbPGAMode
            // 
            this.cbPGAMode.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbPGAMode.FormattingEnabled = true;
            this.cbPGAMode.Location = new System.Drawing.Point(327, 240);
            this.cbPGAMode.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.cbPGAMode.Name = "cbPGAMode";
            this.cbPGAMode.Size = new System.Drawing.Size(135, 24);
            this.cbPGAMode.TabIndex = 17;
            this.cbPGAMode.SelectionChangeCommitted += new System.EventHandler(this.cbPGAMode_SelectionChangeCommitted);
            // 
            // lblVoltMeterText
            // 
            this.lblVoltMeterText.AutoSize = true;
            this.lblVoltMeterText.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblVoltMeterText.Location = new System.Drawing.Point(0, 484);
            this.lblVoltMeterText.Name = "lblVoltMeterText";
            this.lblVoltMeterText.Size = new System.Drawing.Size(117, 17);
            this.lblVoltMeterText.TabIndex = 33;
            this.lblVoltMeterText.Text = "Average Voltage:";
            // 
            // lblCurrMeasRange
            // 
            this.lblCurrMeasRange.AutoSize = true;
            this.lblCurrMeasRange.Location = new System.Drawing.Point(0, 210);
            this.lblCurrMeasRange.Name = "lblCurrMeasRange";
            this.lblCurrMeasRange.Size = new System.Drawing.Size(181, 16);
            this.lblCurrMeasRange.TabIndex = 15;
            this.lblCurrMeasRange.Text = "Current Measurement Range:";
            // 
            // lblInputType
            // 
            this.lblInputType.AutoSize = true;
            this.lblInputType.Location = new System.Drawing.Point(0, 177);
            this.lblInputType.Name = "lblInputType";
            this.lblInputType.Size = new System.Drawing.Size(73, 16);
            this.lblInputType.TabIndex = 14;
            this.lblInputType.Text = "Input Type:";
            // 
            // cbInputType
            // 
            this.cbInputType.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbInputType.FormattingEnabled = true;
            this.cbInputType.Location = new System.Drawing.Point(327, 174);
            this.cbInputType.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.cbInputType.Name = "cbInputType";
            this.cbInputType.Size = new System.Drawing.Size(135, 24);
            this.cbInputType.TabIndex = 13;
            this.cbInputType.SelectionChangeCommitted += new System.EventHandler(this.cbInputType_SelectionChangeCommitted);
            // 
            // tabPageResults
            // 
            this.tabPageResults.Controls.Add(this.panelResultsPlots);
            this.tabPageResults.Location = new System.Drawing.Point(4, 25);
            this.tabPageResults.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.tabPageResults.Name = "tabPageResults";
            this.tabPageResults.Padding = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.tabPageResults.Size = new System.Drawing.Size(1716, 749);
            this.tabPageResults.TabIndex = 1;
            this.tabPageResults.Text = "Results";
            this.tabPageResults.UseVisualStyleBackColor = true;
            // 
            // panelResultsPlots
            // 
            this.panelResultsPlots.Dock = System.Windows.Forms.DockStyle.Fill;
            this.panelResultsPlots.Location = new System.Drawing.Point(3, 4);
            this.panelResultsPlots.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.panelResultsPlots.Name = "panelResultsPlots";
            this.panelResultsPlots.Size = new System.Drawing.Size(1710, 741);
            this.panelResultsPlots.TabIndex = 0;
            // 
            // tabPagePowerSupply
            // 
            this.tabPagePowerSupply.Controls.Add(this.scPowerSupply);
            this.tabPagePowerSupply.Location = new System.Drawing.Point(4, 25);
            this.tabPagePowerSupply.Margin = new System.Windows.Forms.Padding(4);
            this.tabPagePowerSupply.Name = "tabPagePowerSupply";
            this.tabPagePowerSupply.Padding = new System.Windows.Forms.Padding(4);
            this.tabPagePowerSupply.Size = new System.Drawing.Size(1716, 749);
            this.tabPagePowerSupply.TabIndex = 2;
            this.tabPagePowerSupply.Text = "Power Supply";
            this.tabPagePowerSupply.UseVisualStyleBackColor = true;
            // 
            // scPowerSupply
            // 
            this.scPowerSupply.Dock = System.Windows.Forms.DockStyle.Fill;
            this.scPowerSupply.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            this.scPowerSupply.IsSplitterFixed = true;
            this.scPowerSupply.Location = new System.Drawing.Point(4, 4);
            this.scPowerSupply.Margin = new System.Windows.Forms.Padding(4);
            this.scPowerSupply.Name = "scPowerSupply";
            // 
            // scPowerSupply.Panel1
            // 
            this.scPowerSupply.Panel1.AutoScroll = true;
            this.scPowerSupply.Panel1.Controls.Add(this.cbPowerSupplyEnabled);
            this.scPowerSupply.Panel1.Controls.Add(this.cbStopLoggingWithSequence);
            this.scPowerSupply.Panel1.Controls.Add(this.cbStartLoggingWithSequence);
            this.scPowerSupply.Panel1.Controls.Add(this.txtStatus);
            this.scPowerSupply.Panel1.Controls.Add(this.label3);
            this.scPowerSupply.Panel1.Controls.Add(this.label7);
            this.scPowerSupply.Panel1.Controls.Add(this.label2);
            this.scPowerSupply.Panel1.Controls.Add(this.txtRead);
            this.scPowerSupply.Panel1.Controls.Add(this.lblElapsedTime);
            this.scPowerSupply.Panel1.Controls.Add(this.lblTimer);
            this.scPowerSupply.Panel1.Controls.Add(this.label6);
            this.scPowerSupply.Panel1.Controls.Add(this.btnClear);
            this.scPowerSupply.Panel1.Controls.Add(this.btnRemote);
            this.scPowerSupply.Panel1.Controls.Add(this.btnStart);
            this.scPowerSupply.Panel1.Controls.Add(this.label1);
            this.scPowerSupply.Panel1.Controls.Add(this.btnDisable);
            this.scPowerSupply.Panel1.Controls.Add(this.numericUpDown1);
            this.scPowerSupply.Panel1.Controls.Add(this.btnLoad);
            this.scPowerSupply.Panel1.Controls.Add(this.tbxExpl);
            // 
            // scPowerSupply.Panel2
            // 
            this.scPowerSupply.Panel2.Controls.Add(this.scPowerSupplyDisplay);
            this.scPowerSupply.Size = new System.Drawing.Size(1708, 741);
            this.scPowerSupply.SplitterDistance = 275;
            this.scPowerSupply.SplitterWidth = 5;
            this.scPowerSupply.TabIndex = 41;
            // 
            // cbPowerSupplyEnabled
            // 
            this.cbPowerSupplyEnabled.AutoSize = true;
            this.cbPowerSupplyEnabled.CheckAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.cbPowerSupplyEnabled.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cbPowerSupplyEnabled.Location = new System.Drawing.Point(93, 4);
            this.cbPowerSupplyEnabled.Margin = new System.Windows.Forms.Padding(4);
            this.cbPowerSupplyEnabled.Name = "cbPowerSupplyEnabled";
            this.cbPowerSupplyEnabled.Size = new System.Drawing.Size(240, 29);
            this.cbPowerSupplyEnabled.TabIndex = 1;
            this.cbPowerSupplyEnabled.Text = "Enable Power Supply";
            this.cbPowerSupplyEnabled.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.cbPowerSupplyEnabled.UseVisualStyleBackColor = true;
            this.cbPowerSupplyEnabled.CheckedChanged += new System.EventHandler(this.cbPowerSupplyEnabled_CheckedChanged);
            // 
            // cbStopLoggingWithSequence
            // 
            this.cbStopLoggingWithSequence.AutoSize = true;
            this.cbStopLoggingWithSequence.CheckAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.cbStopLoggingWithSequence.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cbStopLoggingWithSequence.Location = new System.Drawing.Point(47, 78);
            this.cbStopLoggingWithSequence.Margin = new System.Windows.Forms.Padding(4);
            this.cbStopLoggingWithSequence.Name = "cbStopLoggingWithSequence";
            this.cbStopLoggingWithSequence.Size = new System.Drawing.Size(284, 29);
            this.cbStopLoggingWithSequence.TabIndex = 41;
            this.cbStopLoggingWithSequence.Text = "Stop Logging with Sequence";
            this.cbStopLoggingWithSequence.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.cbStopLoggingWithSequence.UseVisualStyleBackColor = true;
            this.cbStopLoggingWithSequence.CheckedChanged += new System.EventHandler(this.cbStopLoggingWithSequence_CheckedChanged);
            // 
            // cbStartLoggingWithSequence
            // 
            this.cbStartLoggingWithSequence.AutoSize = true;
            this.cbStartLoggingWithSequence.CheckAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.cbStartLoggingWithSequence.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.cbStartLoggingWithSequence.Location = new System.Drawing.Point(45, 41);
            this.cbStartLoggingWithSequence.Margin = new System.Windows.Forms.Padding(4);
            this.cbStartLoggingWithSequence.Name = "cbStartLoggingWithSequence";
            this.cbStartLoggingWithSequence.Size = new System.Drawing.Size(284, 29);
            this.cbStartLoggingWithSequence.TabIndex = 40;
            this.cbStartLoggingWithSequence.Text = "Start Logging with Sequence";
            this.cbStartLoggingWithSequence.TextAlign = System.Drawing.ContentAlignment.MiddleRight;
            this.cbStartLoggingWithSequence.UseVisualStyleBackColor = true;
            // 
            // txtStatus
            // 
            this.txtStatus.Location = new System.Drawing.Point(127, 154);
            this.txtStatus.Margin = new System.Windows.Forms.Padding(5, 6, 5, 6);
            this.txtStatus.Name = "txtStatus";
            this.txtStatus.ReadOnly = true;
            this.txtStatus.Size = new System.Drawing.Size(228, 22);
            this.txtStatus.TabIndex = 27;
            // 
            // label3
            // 
            this.label3.AutoSize = true;
            this.label3.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label3.Location = new System.Drawing.Point(8, 635);
            this.label3.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label3.Name = "label3";
            this.label3.Size = new System.Drawing.Size(132, 25);
            this.label3.TabIndex = 39;
            this.label3.Text = "Elapsed Time";
            // 
            // label7
            // 
            this.label7.AutoSize = true;
            this.label7.Location = new System.Drawing.Point(5, 158);
            this.label7.Margin = new System.Windows.Forms.Padding(5, 0, 5, 0);
            this.label7.Name = "label7";
            this.label7.Size = new System.Drawing.Size(47, 16);
            this.label7.TabIndex = 26;
            this.label7.Text = "Status:";
            // 
            // label2
            // 
            this.label2.AutoSize = true;
            this.label2.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label2.Location = new System.Drawing.Point(8, 591);
            this.label2.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.label2.Name = "label2";
            this.label2.Size = new System.Drawing.Size(104, 25);
            this.label2.TabIndex = 38;
            this.label2.Text = "Stopwatch";
            // 
            // txtRead
            // 
            this.txtRead.Location = new System.Drawing.Point(127, 117);
            this.txtRead.Margin = new System.Windows.Forms.Padding(5, 6, 5, 6);
            this.txtRead.Name = "txtRead";
            this.txtRead.ReadOnly = true;
            this.txtRead.Size = new System.Drawing.Size(228, 22);
            this.txtRead.TabIndex = 24;
            // 
            // lblElapsedTime
            // 
            this.lblElapsedTime.AutoSize = true;
            this.lblElapsedTime.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblElapsedTime.Location = new System.Drawing.Point(171, 635);
            this.lblElapsedTime.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblElapsedTime.Name = "lblElapsedTime";
            this.lblElapsedTime.Size = new System.Drawing.Size(132, 25);
            this.lblElapsedTime.TabIndex = 37;
            this.lblElapsedTime.Text = "Elapsed Time";
            // 
            // lblTimer
            // 
            this.lblTimer.AutoSize = true;
            this.lblTimer.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblTimer.Location = new System.Drawing.Point(171, 591);
            this.lblTimer.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblTimer.Name = "lblTimer";
            this.lblTimer.Size = new System.Drawing.Size(104, 25);
            this.lblTimer.TabIndex = 35;
            this.lblTimer.Text = "Stopwatch";
            // 
            // label6
            // 
            this.label6.AutoSize = true;
            this.label6.Location = new System.Drawing.Point(9, 121);
            this.label6.Margin = new System.Windows.Forms.Padding(5, 0, 5, 0);
            this.label6.Name = "label6";
            this.label6.Size = new System.Drawing.Size(100, 16);
            this.label6.TabIndex = 23;
            this.label6.Text = "Command sent:";
            // 
            // btnClear
            // 
            this.btnClear.Location = new System.Drawing.Point(207, 466);
            this.btnClear.Margin = new System.Windows.Forms.Padding(5, 6, 5, 6);
            this.btnClear.Name = "btnClear";
            this.btnClear.Size = new System.Drawing.Size(149, 43);
            this.btnClear.TabIndex = 36;
            this.btnClear.Text = "Clear Diagram";
            this.btnClear.UseVisualStyleBackColor = true;
            this.btnClear.Click += new System.EventHandler(this.btnClear_Click);
            // 
            // btnRemote
            // 
            this.btnRemote.Location = new System.Drawing.Point(8, 410);
            this.btnRemote.Margin = new System.Windows.Forms.Padding(5, 6, 5, 6);
            this.btnRemote.Name = "btnRemote";
            this.btnRemote.Size = new System.Drawing.Size(149, 43);
            this.btnRemote.TabIndex = 28;
            this.btnRemote.Text = "Remote Control";
            this.btnRemote.UseVisualStyleBackColor = true;
            this.btnRemote.Click += new System.EventHandler(this.btnRemote_Click);
            // 
            // btnStart
            // 
            this.btnStart.Location = new System.Drawing.Point(8, 522);
            this.btnStart.Margin = new System.Windows.Forms.Padding(5, 6, 5, 6);
            this.btnStart.Name = "btnStart";
            this.btnStart.Size = new System.Drawing.Size(149, 43);
            this.btnStart.TabIndex = 34;
            this.btnStart.Text = "Start";
            this.btnStart.UseVisualStyleBackColor = true;
            this.btnStart.Click += new System.EventHandler(this.btnStart_Click);
            // 
            // label1
            // 
            this.label1.AutoSize = true;
            this.label1.Location = new System.Drawing.Point(264, 193);
            this.label1.Margin = new System.Windows.Forms.Padding(5, 0, 5, 0);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(81, 16);
            this.label1.TabIndex = 33;
            this.label1.Text = "Voltage [kV]";
            // 
            // btnDisable
            // 
            this.btnDisable.Location = new System.Drawing.Point(207, 410);
            this.btnDisable.Margin = new System.Windows.Forms.Padding(5, 6, 5, 6);
            this.btnDisable.Name = "btnDisable";
            this.btnDisable.Size = new System.Drawing.Size(149, 43);
            this.btnDisable.TabIndex = 29;
            this.btnDisable.Text = "Disable Remote";
            this.btnDisable.UseVisualStyleBackColor = true;
            this.btnDisable.Click += new System.EventHandler(this.btnDisable_Click);
            // 
            // numericUpDown1
            // 
            this.numericUpDown1.Location = new System.Drawing.Point(13, 191);
            this.numericUpDown1.Margin = new System.Windows.Forms.Padding(5, 6, 5, 6);
            this.numericUpDown1.Name = "numericUpDown1";
            this.numericUpDown1.Size = new System.Drawing.Size(240, 22);
            this.numericUpDown1.TabIndex = 32;
            this.numericUpDown1.ValueChanged += new System.EventHandler(this.numericUpDown1_ValueChanged);
            this.numericUpDown1.KeyDown += new System.Windows.Forms.KeyEventHandler(this.numericUpDown1_KeyDown);
            // 
            // btnLoad
            // 
            this.btnLoad.Location = new System.Drawing.Point(8, 466);
            this.btnLoad.Margin = new System.Windows.Forms.Padding(5, 6, 5, 6);
            this.btnLoad.Name = "btnLoad";
            this.btnLoad.Size = new System.Drawing.Size(149, 43);
            this.btnLoad.TabIndex = 31;
            this.btnLoad.Text = "Load CSV";
            this.btnLoad.UseVisualStyleBackColor = true;
            this.btnLoad.Click += new System.EventHandler(this.btnLoad_Click);
            // 
            // tbxExpl
            // 
            this.tbxExpl.Location = new System.Drawing.Point(16, 228);
            this.tbxExpl.Margin = new System.Windows.Forms.Padding(5, 6, 5, 6);
            this.tbxExpl.Multiline = true;
            this.tbxExpl.Name = "tbxExpl";
            this.tbxExpl.ReadOnly = true;
            this.tbxExpl.Size = new System.Drawing.Size(344, 169);
            this.tbxExpl.TabIndex = 30;
            this.tbxExpl.Text = resources.GetString("tbxExpl.Text");
            // 
            // scPowerSupplyDisplay
            // 
            this.scPowerSupplyDisplay.Dock = System.Windows.Forms.DockStyle.Fill;
            this.scPowerSupplyDisplay.Location = new System.Drawing.Point(0, 0);
            this.scPowerSupplyDisplay.Margin = new System.Windows.Forms.Padding(4);
            this.scPowerSupplyDisplay.Name = "scPowerSupplyDisplay";
            // 
            // scPowerSupplyDisplay.Panel1
            // 
            this.scPowerSupplyDisplay.Panel1.Controls.Add(this.scPowerSupplyValues);
            this.scPowerSupplyDisplay.Size = new System.Drawing.Size(1428, 741);
            this.scPowerSupplyDisplay.SplitterDistance = 474;
            this.scPowerSupplyDisplay.SplitterWidth = 5;
            this.scPowerSupplyDisplay.TabIndex = 41;
            // 
            // scPowerSupplyValues
            // 
            this.scPowerSupplyValues.Dock = System.Windows.Forms.DockStyle.Fill;
            this.scPowerSupplyValues.Location = new System.Drawing.Point(0, 0);
            this.scPowerSupplyValues.Margin = new System.Windows.Forms.Padding(4);
            this.scPowerSupplyValues.Name = "scPowerSupplyValues";
            this.scPowerSupplyValues.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // scPowerSupplyValues.Panel1
            // 
            this.scPowerSupplyValues.Panel1.Controls.Add(this.lblDebug);
            this.scPowerSupplyValues.Panel1.Controls.Add(this.dataGridView);
            // 
            // scPowerSupplyValues.Panel2
            // 
            this.scPowerSupplyValues.Panel2.Controls.Add(this.listBoxValues);
            this.scPowerSupplyValues.Size = new System.Drawing.Size(474, 741);
            this.scPowerSupplyValues.SplitterDistance = 331;
            this.scPowerSupplyValues.SplitterWidth = 5;
            this.scPowerSupplyValues.TabIndex = 43;
            // 
            // lblDebug
            // 
            this.lblDebug.AutoSize = true;
            this.lblDebug.Font = new System.Drawing.Font("Microsoft Sans Serif", 12F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblDebug.ForeColor = System.Drawing.Color.Red;
            this.lblDebug.Location = new System.Drawing.Point(4, 297);
            this.lblDebug.Margin = new System.Windows.Forms.Padding(4, 0, 4, 0);
            this.lblDebug.Name = "lblDebug";
            this.lblDebug.Size = new System.Drawing.Size(253, 25);
            this.lblDebug.TabIndex = 42;
            this.lblDebug.Text = "Debug Mode is Activated";
            // 
            // dataGridView
            // 
            this.dataGridView.AllowUserToAddRows = false;
            this.dataGridView.AllowUserToDeleteRows = false;
            this.dataGridView.AutoSizeColumnsMode = System.Windows.Forms.DataGridViewAutoSizeColumnsMode.AllCells;
            this.dataGridView.AutoSizeRowsMode = System.Windows.Forms.DataGridViewAutoSizeRowsMode.AllCells;
            this.dataGridView.ColumnHeadersHeightSizeMode = System.Windows.Forms.DataGridViewColumnHeadersHeightSizeMode.AutoSize;
            this.dataGridView.Dock = System.Windows.Forms.DockStyle.Fill;
            this.dataGridView.Location = new System.Drawing.Point(0, 0);
            this.dataGridView.Margin = new System.Windows.Forms.Padding(5, 6, 5, 6);
            this.dataGridView.Name = "dataGridView";
            this.dataGridView.ReadOnly = true;
            this.dataGridView.RowHeadersWidth = 62;
            this.dataGridView.Size = new System.Drawing.Size(474, 331);
            this.dataGridView.TabIndex = 13;
            // 
            // listBoxValues
            // 
            this.listBoxValues.Dock = System.Windows.Forms.DockStyle.Fill;
            this.listBoxValues.FormattingEnabled = true;
            this.listBoxValues.ItemHeight = 16;
            this.listBoxValues.Location = new System.Drawing.Point(0, 0);
            this.listBoxValues.Margin = new System.Windows.Forms.Padding(5, 6, 5, 6);
            this.listBoxValues.Name = "listBoxValues";
            this.listBoxValues.Size = new System.Drawing.Size(474, 405);
            this.listBoxValues.TabIndex = 40;
            // 
            // cbSaveToFolder
            // 
            this.cbSaveToFolder.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this.cbSaveToFolder.AutoSize = true;
            this.cbSaveToFolder.Location = new System.Drawing.Point(182, 106);
            this.cbSaveToFolder.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.cbSaveToFolder.Name = "cbSaveToFolder";
            this.cbSaveToFolder.Size = new System.Drawing.Size(155, 20);
            this.cbSaveToFolder.TabIndex = 13;
            this.cbSaveToFolder.Text = "Save Files To Folder";
            this.cbSaveToFolder.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.cbSaveToFolder.UseVisualStyleBackColor = true;
            this.cbSaveToFolder.CheckedChanged += new System.EventHandler(this.chbSaveToFolder_CheckedChanged);
            // 
            // btnResetAllMeasurements
            // 
            this.btnResetAllMeasurements.Dock = System.Windows.Forms.DockStyle.Fill;
            this.btnResetAllMeasurements.Location = new System.Drawing.Point(0, 0);
            this.btnResetAllMeasurements.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnResetAllMeasurements.Name = "btnResetAllMeasurements";
            this.btnResetAllMeasurements.Size = new System.Drawing.Size(535, 103);
            this.btnResetAllMeasurements.TabIndex = 12;
            this.btnResetAllMeasurements.Text = "Reset All Measurements";
            this.btnResetAllMeasurements.UseVisualStyleBackColor = true;
            this.btnResetAllMeasurements.Click += new System.EventHandler(this.btnResetAllMeasurements_Click);
            // 
            // scGeneralConfig
            // 
            this.scGeneralConfig.Dock = System.Windows.Forms.DockStyle.Fill;
            this.scGeneralConfig.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            this.scGeneralConfig.Location = new System.Drawing.Point(0, 0);
            this.scGeneralConfig.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.scGeneralConfig.Name = "scGeneralConfig";
            // 
            // scGeneralConfig.Panel1
            // 
            this.scGeneralConfig.Panel1.Controls.Add(this.tbBaudRate);
            this.scGeneralConfig.Panel1.Controls.Add(this.label12);
            this.scGeneralConfig.Panel1.Controls.Add(this.btnRefreshPorts);
            this.scGeneralConfig.Panel1.Controls.Add(this.cbConnectedPorts);
            this.scGeneralConfig.Panel1.Controls.Add(this.lblConnectedPorts);
            this.scGeneralConfig.Panel1.Controls.Add(this.cbAvailablePorts);
            this.scGeneralConfig.Panel1.Controls.Add(this.lblSerialBuffer);
            this.scGeneralConfig.Panel1.Controls.Add(this.pbBuffer);
            this.scGeneralConfig.Panel1.Controls.Add(this.lblTcpDataRate);
            this.scGeneralConfig.Panel1.Controls.Add(this.lblTcpSampleRate);
            this.scGeneralConfig.Panel1.Controls.Add(this.cbHidePlots);
            this.scGeneralConfig.Panel1.Controls.Add(this.btnInfo);
            this.scGeneralConfig.Panel1.Controls.Add(this.lvlAvailablePorts);
            this.scGeneralConfig.Panel1.Controls.Add(this.btnAddConnection);
            // 
            // scGeneralConfig.Panel2
            // 
            this.scGeneralConfig.Panel2.Controls.Add(this.scLogAndReset);
            this.scGeneralConfig.Size = new System.Drawing.Size(1724, 103);
            this.scGeneralConfig.SplitterDistance = 820;
            this.scGeneralConfig.SplitterWidth = 3;
            this.scGeneralConfig.TabIndex = 44;
            // 
            // tbBaudRate
            // 
            this.tbBaudRate.Location = new System.Drawing.Point(146, 76);
            this.tbBaudRate.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.tbBaudRate.Name = "tbBaudRate";
            this.tbBaudRate.Size = new System.Drawing.Size(145, 22);
            this.tbBaudRate.TabIndex = 40;
            this.tbBaudRate.TextAlign = System.Windows.Forms.HorizontalAlignment.Right;
            // 
            // label12
            // 
            this.label12.AllowDrop = true;
            this.label12.AutoSize = true;
            this.label12.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Regular, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.label12.Location = new System.Drawing.Point(148, 59);
            this.label12.Name = "label12";
            this.label12.Size = new System.Drawing.Size(79, 17);
            this.label12.TabIndex = 39;
            this.label12.Text = "Baud Rate:";
            // 
            // btnRefreshPorts
            // 
            this.btnRefreshPorts.Location = new System.Drawing.Point(7, 59);
            this.btnRefreshPorts.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnRefreshPorts.Name = "btnRefreshPorts";
            this.btnRefreshPorts.Size = new System.Drawing.Size(136, 42);
            this.btnRefreshPorts.TabIndex = 34;
            this.btnRefreshPorts.Text = "Refresh Ports";
            this.btnRefreshPorts.UseVisualStyleBackColor = true;
            // 
            // cbConnectedPorts
            // 
            this.cbConnectedPorts.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbConnectedPorts.FormattingEnabled = true;
            this.cbConnectedPorts.Items.AddRange(new object[] {
            "sender1"});
            this.cbConnectedPorts.Location = new System.Drawing.Point(364, 28);
            this.cbConnectedPorts.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.cbConnectedPorts.Name = "cbConnectedPorts";
            this.cbConnectedPorts.Size = new System.Drawing.Size(285, 24);
            this.cbConnectedPorts.TabIndex = 37;
            // 
            // lblConnectedPorts
            // 
            this.lblConnectedPorts.AllowDrop = true;
            this.lblConnectedPorts.AutoSize = true;
            this.lblConnectedPorts.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lblConnectedPorts.Location = new System.Drawing.Point(359, 8);
            this.lblConnectedPorts.Name = "lblConnectedPorts";
            this.lblConnectedPorts.Size = new System.Drawing.Size(133, 17);
            this.lblConnectedPorts.TabIndex = 38;
            this.lblConnectedPorts.Text = "Connected Ports:";
            // 
            // cbAvailablePorts
            // 
            this.cbAvailablePorts.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.cbAvailablePorts.FormattingEnabled = true;
            this.cbAvailablePorts.Items.AddRange(new object[] {
            "1111"});
            this.cbAvailablePorts.Location = new System.Drawing.Point(7, 28);
            this.cbAvailablePorts.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.cbAvailablePorts.Name = "cbAvailablePorts";
            this.cbAvailablePorts.Size = new System.Drawing.Size(135, 24);
            this.cbAvailablePorts.TabIndex = 33;
            // 
            // lblSerialBuffer
            // 
            this.lblSerialBuffer.AutoSize = true;
            this.lblSerialBuffer.Location = new System.Drawing.Point(359, 59);
            this.lblSerialBuffer.Name = "lblSerialBuffer";
            this.lblSerialBuffer.Size = new System.Drawing.Size(82, 16);
            this.lblSerialBuffer.TabIndex = 41;
            this.lblSerialBuffer.Text = "Serial Buffer:";
            // 
            // pbBuffer
            // 
            this.pbBuffer.Location = new System.Drawing.Point(452, 59);
            this.pbBuffer.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.pbBuffer.MarqueeAnimationSpeed = 1;
            this.pbBuffer.Name = "pbBuffer";
            this.pbBuffer.Size = new System.Drawing.Size(197, 16);
            this.pbBuffer.TabIndex = 42;
            // 
            // lblTcpDataRate
            // 
            this.lblTcpDataRate.AutoSize = true;
            this.lblTcpDataRate.Location = new System.Drawing.Point(359, 78);
            this.lblTcpDataRate.Name = "lblTcpDataRate";
            this.lblTcpDataRate.Size = new System.Drawing.Size(96, 16);
            this.lblTcpDataRate.TabIndex = 43;
            this.lblTcpDataRate.Text = "TCP rate: 0 B/s";
            // 
            // lblTcpSampleRate
            // 
            this.lblTcpSampleRate.AutoSize = true;
            this.lblTcpSampleRate.Location = new System.Drawing.Point(520, 78);
            this.lblTcpSampleRate.Name = "lblTcpSampleRate";
            this.lblTcpSampleRate.Size = new System.Drawing.Size(142, 16);
            this.lblTcpSampleRate.TabIndex = 44;
            this.lblTcpSampleRate.Text = "Parsed samples: 0 S/s";
            // 
            // cbHidePlots
            // 
            this.cbHidePlots.AutoSize = true;
            this.cbHidePlots.Location = new System.Drawing.Point(665, 30);
            this.cbHidePlots.Name = "cbHidePlots";
            this.cbHidePlots.Size = new System.Drawing.Size(84, 20);
            this.cbHidePlots.TabIndex = 45;
            this.cbHidePlots.Text = "Hide Plot";
            this.cbHidePlots.UseVisualStyleBackColor = true;
            // 
            // btnInfo
            // 
            this.btnInfo.Location = new System.Drawing.Point(756, 24);
            this.btnInfo.Name = "btnInfo";
            this.btnInfo.Size = new System.Drawing.Size(75, 30);
            this.btnInfo.TabIndex = 46;
            this.btnInfo.Text = "Info";
            this.btnInfo.UseVisualStyleBackColor = true;
            this.btnInfo.Click += new System.EventHandler(this.btnInfo_Click);
            // 
            // lvlAvailablePorts
            // 
            this.lvlAvailablePorts.AllowDrop = true;
            this.lvlAvailablePorts.AutoSize = true;
            this.lvlAvailablePorts.Font = new System.Drawing.Font("Microsoft Sans Serif", 8.25F, System.Drawing.FontStyle.Bold, System.Drawing.GraphicsUnit.Point, ((byte)(0)));
            this.lvlAvailablePorts.Location = new System.Drawing.Point(12, 9);
            this.lvlAvailablePorts.Name = "lvlAvailablePorts";
            this.lvlAvailablePorts.Size = new System.Drawing.Size(122, 17);
            this.lvlAvailablePorts.TabIndex = 35;
            this.lvlAvailablePorts.Text = "Available Ports:";
            // 
            // btnAddConnection
            // 
            this.btnAddConnection.Location = new System.Drawing.Point(146, 13);
            this.btnAddConnection.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.btnAddConnection.Name = "btnAddConnection";
            this.btnAddConnection.Size = new System.Drawing.Size(147, 42);
            this.btnAddConnection.TabIndex = 36;
            this.btnAddConnection.Text = "Add Connection";
            this.btnAddConnection.UseVisualStyleBackColor = true;
            // 
            // scLogAndReset
            // 
            this.scLogAndReset.Dock = System.Windows.Forms.DockStyle.Fill;
            this.scLogAndReset.FixedPanel = System.Windows.Forms.FixedPanel.Panel2;
            this.scLogAndReset.IsSplitterFixed = true;
            this.scLogAndReset.Location = new System.Drawing.Point(0, 0);
            this.scLogAndReset.Margin = new System.Windows.Forms.Padding(4);
            this.scLogAndReset.Name = "scLogAndReset";
            // 
            // scLogAndReset.Panel1
            // 
            this.scLogAndReset.Panel1.Controls.Add(this.btnResetAllMeasurements);
            // 
            // scLogAndReset.Panel2
            // 
            this.scLogAndReset.Panel2.Controls.Add(this.cbLogFileFormat);
            this.scLogAndReset.Panel2.Controls.Add(this.lblLogFormat);
            this.scLogAndReset.Panel2.Controls.Add(this.cbSaveToFolder);
            this.scLogAndReset.Panel2.Controls.Add(this.btnLoggingControl);
            this.scLogAndReset.Panel2.Controls.Add(this.cbAutoFileNumbering);
            this.scLogAndReset.Panel2.Controls.Add(this.tbLogFileName);
            this.scLogAndReset.Panel2.Controls.Add(this.lblSelectedDirectory);
            this.scLogAndReset.Panel2.Controls.Add(this.lblLogLocation);
            this.scLogAndReset.Panel2.Controls.Add(this.btnOpenFileDialog);
            this.scLogAndReset.Panel2.Controls.Add(this.lblSelectedDirectoryText);
            this.scLogAndReset.Panel2MinSize = 342;
            this.scLogAndReset.Size = new System.Drawing.Size(901, 103);
            this.scLogAndReset.SplitterDistance = 535;
            this.scLogAndReset.SplitterWidth = 5;
            this.scLogAndReset.TabIndex = 0;
            // 
            // scWindow
            // 
            this.scWindow.Dock = System.Windows.Forms.DockStyle.Fill;
            this.scWindow.FixedPanel = System.Windows.Forms.FixedPanel.Panel1;
            this.scWindow.Location = new System.Drawing.Point(0, 0);
            this.scWindow.Margin = new System.Windows.Forms.Padding(3, 2, 3, 2);
            this.scWindow.Name = "scWindow";
            this.scWindow.Orientation = System.Windows.Forms.Orientation.Horizontal;
            // 
            // scWindow.Panel1
            // 
            this.scWindow.Panel1.Controls.Add(this.scGeneralConfig);
            // 
            // scWindow.Panel2
            // 
            this.scWindow.Panel2.Controls.Add(this.tabControl);
            this.scWindow.Size = new System.Drawing.Size(1724, 885);
            this.scWindow.SplitterDistance = 103;
            this.scWindow.TabIndex = 44;
            // 
            // toolTip
            // 
            this.toolTip.AutoPopDelay = 5000;
            this.toolTip.InitialDelay = 300;
            this.toolTip.ReshowDelay = 100;
            // 
            // MainForm
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 16F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(1724, 885);
            this.Controls.Add(this.scWindow);
            this.Margin = new System.Windows.Forms.Padding(3, 4, 3, 4);
            this.Name = "MainForm";
            this.Text = "pA-Sensor - Not Connected";
            this.FormClosing += new System.Windows.Forms.FormClosingEventHandler(this.MainForm_FormClosing);
            this.FormClosed += new System.Windows.Forms.FormClosedEventHandler(this.MainForm_FormClosed);
            this.tabControl.ResumeLayout(false);
            this.tabPageConfig.ResumeLayout(false);
            this.scConfigTab.Panel1.ResumeLayout(false);
            this.scConfigTab.Panel1.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scConfigTab)).EndInit();
            this.scConfigTab.ResumeLayout(false);
            this.tabPageResults.ResumeLayout(false);
            this.tabPagePowerSupply.ResumeLayout(false);
            this.scPowerSupply.Panel1.ResumeLayout(false);
            this.scPowerSupply.Panel1.PerformLayout();
            this.scPowerSupply.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.scPowerSupply)).EndInit();
            this.scPowerSupply.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.numericUpDown1)).EndInit();
            this.scPowerSupplyDisplay.Panel1.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.scPowerSupplyDisplay)).EndInit();
            this.scPowerSupplyDisplay.ResumeLayout(false);
            this.scPowerSupplyValues.Panel1.ResumeLayout(false);
            this.scPowerSupplyValues.Panel1.PerformLayout();
            this.scPowerSupplyValues.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.scPowerSupplyValues)).EndInit();
            this.scPowerSupplyValues.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.dataGridView)).EndInit();
            this.scGeneralConfig.Panel1.ResumeLayout(false);
            this.scGeneralConfig.Panel1.PerformLayout();
            this.scGeneralConfig.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.scGeneralConfig)).EndInit();
            this.scGeneralConfig.ResumeLayout(false);
            this.scLogAndReset.Panel1.ResumeLayout(false);
            this.scLogAndReset.Panel2.ResumeLayout(false);
            this.scLogAndReset.Panel2.PerformLayout();
            ((System.ComponentModel.ISupportInitialize)(this.scLogAndReset)).EndInit();
            this.scLogAndReset.ResumeLayout(false);
            this.scWindow.Panel1.ResumeLayout(false);
            this.scWindow.Panel2.ResumeLayout(false);
            ((System.ComponentModel.ISupportInitialize)(this.scWindow)).EndInit();
            this.scWindow.ResumeLayout(false);
            this.ResumeLayout(false);

        }


        #endregion
        private System.Windows.Forms.Button btnLoggingControl;
        private System.Windows.Forms.TextBox tbLogFileName;
        private System.Windows.Forms.SaveFileDialog saveFileDialog;
        private System.Windows.Forms.Label lblLogLocation;
        private System.Windows.Forms.CheckBox cbAutoFileNumbering;
        private System.Windows.Forms.Label lblLogFormat;
        private System.Windows.Forms.ComboBox cbLogFileFormat;
        private System.Windows.Forms.Button btnOpenFileDialog;
        private System.Windows.Forms.Label lblSelectedDirectoryText;
        private System.Windows.Forms.Label lblSelectedDirectory;
        private System.Windows.Forms.OpenFileDialog openFileDialog;
        private System.Windows.Forms.TabControl tabControl;
        private System.Windows.Forms.TabPage tabPageResults;
        private System.Windows.Forms.Panel panelResultsPlots;
        private System.Windows.Forms.TabPage tabPageConfig;
        private System.Windows.Forms.ComboBox cbSensorId;
        private System.Windows.Forms.ComboBox cbCurrMeasRange;
        private System.Windows.Forms.Label lblCalibration;
        private System.Windows.Forms.ComboBox cbCalibration;
        private System.Windows.Forms.Button btnNull;
        private System.Windows.Forms.Label lblCurrMeter;
        private System.Windows.Forms.Label lblVoltMeter;
        private System.Windows.Forms.Label lblCurrMeterText;
        private System.Windows.Forms.Label lblVoltMeterText;
        private System.Windows.Forms.Label label4;
        private System.Windows.Forms.ComboBox cbInputType;
        private System.Windows.Forms.Label lblInputType;
        private System.Windows.Forms.Label lblCurrMeasRange;
        private System.Windows.Forms.ComboBox cbPGAMode;
        private System.Windows.Forms.Label lbPGAMode;
        private System.Windows.Forms.Label lblPGAGain;
        private System.Windows.Forms.Label lblSamplingRate;
        private System.Windows.Forms.ComboBox cbPGAGain;
        private System.Windows.Forms.Label lblVoltMeasRange;
        private System.Windows.Forms.Label lblVoltInConfig;
        private System.Windows.Forms.Label lblVoltMeasRangeText;
        private System.Windows.Forms.ComboBox cbVoltInConfig;
        private System.Windows.Forms.Label lblAveragingTime;
        private System.Windows.Forms.SplitContainer scGeneralConfig;
        private System.Windows.Forms.SplitContainer scWindow;
        private System.Windows.Forms.SplitContainer scConfigTab;
        private System.Windows.Forms.Button btnResetAllMeasurements;
        private System.Windows.Forms.Timer bufferUpdateTimer;
        private System.Windows.Forms.Button btnRenameSensor;
        private System.Windows.Forms.Label lblPlotTime;
        private System.Windows.Forms.TextBox tbPlotTime;
        private System.Windows.Forms.CheckBox cbSaveToFolder;
        private System.Windows.Forms.SplitContainer scLogAndReset;
        private System.Windows.Forms.TextBox tbAveragingTime;
        private System.Windows.Forms.Label lblInvalidVoltage;
        private System.Windows.Forms.Label lblInvalidCurrent;
        private System.Windows.Forms.Label lblInvalidVoltageText;
        private System.Windows.Forms.Label lblInvalidCurrentText;
        private System.Windows.Forms.TabPage tabPagePowerSupply;
        private System.Windows.Forms.Label label3;
        private System.Windows.Forms.Label lblElapsedTime;
        private System.Windows.Forms.Label lblTimer;
        private System.Windows.Forms.Button btnClear;
        private System.Windows.Forms.Button btnStart;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.NumericUpDown numericUpDown1;
        private System.Windows.Forms.Button btnLoad;
        private System.Windows.Forms.TextBox tbxExpl;
        private System.Windows.Forms.Button btnDisable;
        private System.Windows.Forms.Button btnRemote;
        private System.Windows.Forms.Label label6;
        private System.Windows.Forms.TextBox txtRead;
        private System.Windows.Forms.Label label7;
        private System.Windows.Forms.TextBox txtStatus;
        private System.Windows.Forms.SplitContainer scPowerSupply;
        private System.Windows.Forms.SplitContainer scPowerSupplyDisplay;
        private System.Windows.Forms.CheckBox cbPowerSupplyEnabled;
        private System.Windows.Forms.SplitContainer scPowerSupplyValues;
        private System.Windows.Forms.DataGridView dataGridView;
        private System.Windows.Forms.ListBox listBoxValues;
        private System.Windows.Forms.CheckBox cbStartLoggingWithSequence;
        private System.Windows.Forms.CheckBox cbStopLoggingWithSequence;
        private System.Windows.Forms.TextBox tbSamplingRate;
        private System.Windows.Forms.Label lblTimeDeviation;
        private System.Windows.Forms.Label lblTimeDeviationText;
        private System.Windows.Forms.Label lblTimeDeviationPercentage;
        private System.Windows.Forms.Label lblTimeDeviationPercentageText;
        private System.Windows.Forms.ToolTip toolTip;
        private System.Windows.Forms.Label label2;
        private System.Windows.Forms.Label lblDebug;
        private System.Windows.Forms.TextBox tbBaudRate;
        private System.Windows.Forms.Label label12;
        private System.Windows.Forms.Button btnRefreshPorts;
        private System.Windows.Forms.ComboBox cbConnectedPorts;
        private System.Windows.Forms.Label lblConnectedPorts;
        private System.Windows.Forms.ComboBox cbAvailablePorts;
        private System.Windows.Forms.Label lblSerialBuffer;
        private System.Windows.Forms.ProgressBar pbBuffer;
        private System.Windows.Forms.Label lblTcpDataRate;
        private System.Windows.Forms.Label lblTcpSampleRate;
        private System.Windows.Forms.CheckBox cbHidePlots;
        private System.Windows.Forms.Button btnInfo;
        private System.Windows.Forms.Label lvlAvailablePorts;
        private System.Windows.Forms.Button btnAddConnection;
    }
}

