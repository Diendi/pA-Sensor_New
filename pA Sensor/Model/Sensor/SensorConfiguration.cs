using pA_Sensor.Presenter.ConfigurationUtils;
using System;
using System.Linq;

namespace pA_Sensor.Model.Sensor
{
    public class SensorConfiguration
    {

        public SensorConfiguration ()
        {
            // Initialize all properties to default values using StandardSensorConfig constants
            calibratedSensor = StandardSensorConfig.DefaultCalibratedSensor;
            samplingRateHz = StandardSensorConfig.DefaultSamplingRate;
            pgaMode = StandardSensorConfig.DefaultPGAMode;
            inputType = StandardSensorConfig.DefaultInputType;
            pgaGain = StandardSensorConfig.DefaultPGAGain;
            voltageInputConfig = StandardSensorConfig.DefaultVoltInputConfig;
            currentRange = StandardSensorConfig.DefaultCurrentRange;

            // Precompute constants for optimized calculations
            PrecomputeConstants();

            // Update the Samplingrate on the sensor to the default value
            OnRemoteConfigurationChanged?.Invoke(this, new RemoteConfigurationChangedEventArgs(false, false)
            {
                SamplingRateChanged = true,
                NewSamplingRate = samplingRateHz
            });
        }

        // --- CONSTRUCTOR ---
        public SensorConfiguration (UserInputDTO userInputDTO)
        {
            ApplyUserInput(userInputDTO);
        }

        // --- EVENTS ---
        public event EventHandler<UserInputDTO> OnSensorConfigurationChanged;
        public event EventHandler<RemoteConfigurationChangedEventArgs> OnRemoteConfigurationChanged;

        // --- PUBLIC PROPERTIES ---
        public bool IsOffsetCalibrated => offsetCalibrated;
        public double Ts => (double)1 / samplingRateHz;
        public double SamplingRateHz => samplingRateHz;
        public bool IsSamplingRatePending { get; private set; }
        public bool IsPgaConfigPending { get; private set; }
        public double[] CurrentLimits => currentLimits;
        public double[] VoltageLimits => voltageLimits;

        private double[] currentLimits;
        private double[] voltageLimits;

        // --- USER-SELECTED CONFIGURATION PROPERTIES ---
        private CalibratedSensors calibratedSensor { get; set; }
        private InputType inputType { get; set; }
        private VoltageInputConfiguration voltageInputConfig { get; set; }
        private PGAMode pgaMode { get; set; }
        private PGAMode pgaModeOld { get; set; }
        private double pgaGainNew { get; set; }
        private double pgaGain { get; set; }
        private CurrentRange currentRange { get; set; }
        private int samplingRateHzNew { get; set; }
        private int samplingRateHz { get; set; }

        // --- DERIVED CONSTANTS FOR CALCULATIONS ---
        private double k_v { get; set; }
        private double k_i { get; set; }
        private double R_g { get; set; }
        private double V_bias { get; set; }

        // --- OFFSET CALIBRATION PROPERTIES ---
        private bool offsetCalibrated { get; set; } = false;
        private double offsetVoltage { get; set; } = 0.0;
        private double offsetCurrent { get; set; } = 0.0;

        // --- HARDWARE DERIVED CONSTANTS FOR CALCULATIONS ---
        private const double v_conv_hvdc_mon = 999; // TODO! Not yet implemented
        private const double R_div1 = 998000.0;
        private const double R_div2 = 4530.0;
        private const double R_div_ext = 280e6;
        private const double R_div_Will = 96.6e3;
        private const double V_ref = 3.3;
        private int adcRange { get; set; } = 4095;

        // --- PRECOMPUTED CONSTANTS ---
        private double precomputedKv;
        private double precomputedDivider280MOhm;
        private double precomputedWillMeasurement;
        private double precomputedPgaGainKiRg;
        private double VLsb;
        private Func<double, double> voltageConversionFunction;

        // --- UTILITY METHODS ---
        public string InputTypeDisplay => inputType.ToString();
        public string VoltageInputConfigDisplay => voltageInputConfig.ToString();
        public string PGAModeDisplay => pgaMode.ToString();

        /// <summary>
        /// Precomputes constants for optimized calculations.
        /// </summary>
        private void PrecomputeConstants ()
        {
            // Precompute V_bias based on input type
            switch (inputType)
            {
                case InputType.AC:
                    V_bias = V_ref / 2;
                    break;
                case InputType.DC:
                    V_bias = 0;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(inputType), "Invalid input type.");
            }

            // Precompute constants for ADC conversion
            VLsb = V_ref / adcRange;
            // Precompute constants for voltage conversion
            k_v = ConfigurationMapper.VoltageCalibrationFactors[calibratedSensor][voltageInputConfig];
            precomputedKv = (R_div2 + R_div1) / R_div2 * k_v;
            precomputedDivider280MOhm = (R_div_ext + R_div1 + R_div2) / (R_div1 + R_div2);
            precomputedWillMeasurement = (R_div_Will + R_div1 + R_div2) / (R_div1 + R_div2);

            // Precompute constants for current conversion
            R_g = ConfigurationMapper.RgOptions[currentRange];
            k_i = ConfigurationMapper.CurrentCalibrationFactors[calibratedSensor][currentRange];
            var reciprocalPgaGain = pgaGain != 0 ? 1.0 / pgaGain : 1.0;
            precomputedPgaGainKiRg = reciprocalPgaGain * k_i / R_g;

            // Update voltage conversion function
            switch (voltageInputConfig)
            {
                case VoltageInputConfiguration.Direct:
                    voltageConversionFunction = inputVoltage => inputVoltage - offsetVoltage;
                    break;
                case VoltageInputConfiguration.Divider280MOhm:
                    voltageConversionFunction = inputVoltage => inputVoltage * precomputedDivider280MOhm - offsetVoltage;
                    break;
                case VoltageInputConfiguration.HVDCLabMonitor:
                    voltageConversionFunction = inputVoltage => inputVoltage * v_conv_hvdc_mon - offsetVoltage;
                    break;
                case VoltageInputConfiguration.WillMeasurement:
                    voltageConversionFunction = inputVoltage => inputVoltage * precomputedWillMeasurement - offsetVoltage;
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(voltageInputConfig), "Invalid voltage input configuration.");
            }

            ComputeLimits();
        }

        private void ComputeLimits ()
        {
            currentLimits = (double[])ConfigurationMapper.CurrentLimits[inputType][currentRange].Clone();
            voltageLimits = (double[])ConfigurationMapper.VoltageLimits[inputType][voltageInputConfig].Clone();

            // Adjust limits based on the current PGA gain
            if (pgaGain != 0)
            {
                for (int i = 0; i < currentLimits.Length; i++)
                {
                    currentLimits[i] /= pgaGain;
                }

                for (int i = 0; i < voltageLimits.Length; i++)
                {
                    voltageLimits[i] /= pgaGain;
                }
            }

            if (IsOffsetCalibrated)
            {
                for (int i = 0; i < currentLimits.Length; i++)
                {
                    currentLimits[i] -= offsetCurrent;
                }
                for (int i = 0; i < voltageLimits.Length; i++)

                {
                    voltageLimits[i] -= offsetVoltage;
                }
            }
        }

        /// <summary>
        /// Checks if the value is within the valid ADC range using an efficient unsigned comparison.
        /// </summary>
        private bool IsWithinAdcRange (int value)
        {
            return unchecked((uint)value) <= (uint)adcRange;
        }

        /// <summary>
        /// Converts the raw ADC value to a voltage value based on the selected configuration.
        /// Optimized for performance by precomputing constants.
        /// </summary>
        public double ConvertToVoltage (int voltageData)
        {
            if (!IsWithinAdcRange(voltageData))
            {
                return double.NaN; // Invalid ADC value
            }
            double inputVoltage = ((voltageData * VLsb) - V_bias) * precomputedKv;
            var result = voltageConversionFunction(inputVoltage);
            return result;
        }

        /// <summary>
        /// Converts the raw ADC value to a current value based on the selected configuration.
        /// Optimized for performance by precomputing constants.
        /// </summary>
        public double ConvertToCurrent (int currentData)
        {
            if (!IsWithinAdcRange(currentData))
            {
                return double.NaN; // Invalid ADC value
            }
            return ((double)(currentData * VLsb) - V_bias) * precomputedPgaGainKiRg - offsetCurrent;
        }

        /// <summary>
        /// Applies the user input DTO to the sensor configuration.
        /// </summary>
        public void ApplyUserInput (UserInputDTO dto)
        {
            // Map string values to internal values using ConfigurationMapper dictionaries
            if (!string.IsNullOrEmpty(dto.InputType) && ConfigurationMapper.InputTypeOptions.ContainsKey(dto.InputType))
                inputType = ConfigurationMapper.InputTypeOptions[dto.InputType];

            if (!string.IsNullOrEmpty(dto.VoltInput) && ConfigurationMapper.VoltInputConfigOptions.ContainsKey(dto.VoltInput))
                voltageInputConfig = ConfigurationMapper.VoltInputConfigOptions[dto.VoltInput];

            // Parse current range string to enum using helper
            if (!string.IsNullOrEmpty(dto.CurrRange))
                currentRange = ConfigurationMapper.GetCurrentRangeFromString(dto.CurrRange);

            if (!string.IsNullOrEmpty(dto.PGAMode) && ConfigurationMapper.PGAModeOptions.ContainsKey(dto.PGAMode))
                pgaMode = ConfigurationMapper.PGAModeOptions[dto.PGAMode];

            if (!string.IsNullOrEmpty(dto.PGAGain) && ConfigurationMapper.PGAGainOptions.ContainsKey(dto.PGAGain))
                pgaGainNew = ConfigurationMapper.PGAGainOptions[dto.PGAGain];

            samplingRateHzNew = dto.SamplingRate;

            if (!string.IsNullOrEmpty(dto.CalibratedSensor) && ConfigurationMapper.CalibrationOptions.ContainsKey(dto.CalibratedSensor))
                calibratedSensor = ConfigurationMapper.CalibrationOptions[dto.CalibratedSensor];

            bool samplingRateChanged = samplingRateHzNew != samplingRateHz;
            bool pgaChanged = pgaGainNew != pgaGain || pgaMode != pgaModeOld;

            IsSamplingRatePending = samplingRateChanged;
            IsPgaConfigPending = pgaChanged || pgaMode == PGAMode.Auto; // In Auto mode, Pga can change dynamically

            if (samplingRateChanged || pgaChanged)
            {
                OnRemoteConfigurationChanged?.Invoke(this, new RemoteConfigurationChangedEventArgs(samplingRateChanged, pgaChanged)
                {
                    NewPgaMode = PGAModeDisplay,
                    NewPgaGain = pgaGainNew,
                    NewSamplingRate = samplingRateHzNew
                });
            }
            pgaModeOld = pgaMode;

            PrecomputeConstants();
            OnSensorConfigurationChanged?.Invoke(this, ToDTO());
        }

        /// <summary>
        /// Converts the current sensor configuration to a Data Transfer Object (DTO).
        /// </summary>
        public UserInputDTO ToDTO ()
        {
            // Find display strings for each value
            string inputTypeStr = ConfigurationMapper.InputTypeOptions.FirstOrDefault(x => x.Value == inputType).Key;
            string voltInputStr = ConfigurationMapper.VoltInputConfigOptions.FirstOrDefault(x => x.Value == voltageInputConfig).Key;
            string currRangeStr = ConfigurationMapper.GetCurrentRangeDisplay(inputType, currentRange);
            string pgaModeStr = ConfigurationMapper.PGAModeOptions.FirstOrDefault(x => x.Value == pgaMode).Key;
            string pgaGainStr = ConfigurationMapper.PGAGainOptions.FirstOrDefault(x => x.Value == pgaGain).Key;
            string calibratedSensorStr = ConfigurationMapper.CalibrationOptions.FirstOrDefault(x => x.Value == calibratedSensor).Key;

            return new UserInputDTO
            {
                InputType = inputTypeStr,
                CurrRange = currRangeStr,
                VoltInput = voltInputStr,
                PGAMode = pgaModeStr,
                PGAGain = pgaGainStr,
                SamplingRate = samplingRateHz,
                CalibratedSensor = calibratedSensorStr,
                IsNulled = offsetCalibrated
            };
        }

        public void SetOffset (double offsetCurrent, double offsetVoltage)
        {
            this.offsetCurrent = offsetCurrent;
            this.offsetVoltage = offsetVoltage;
            offsetCalibrated = true;

            PrecomputeConstants();
        }
        public void ResetOffset ()
        {
            offsetCurrent = 0.0;
            offsetVoltage = 0.0;
            offsetCalibrated = false;

            PrecomputeConstants();
        }

        /// <summary>
        /// Confirms the remote change, updates the pending flags, and saves the new values.
        /// </summary>
        public void ConfirmRemoteChange (int? newSamplingRate, int? newPgaGain)
        {
            if (IsSamplingRatePending && newSamplingRate.HasValue)
            {
                samplingRateHz = newSamplingRate.Value;
                IsSamplingRatePending = false;
            }
            if (IsPgaConfigPending && newPgaGain.HasValue)
            {
                pgaGain = newPgaGain.Value;
                if (pgaMode != PGAMode.Auto)
                    IsPgaConfigPending = false;
            }
            PrecomputeConstants();
            OnSensorConfigurationChanged?.Invoke(this, ToDTO());
        }
    }

    public class RemoteConfigurationChangedEventArgs : EventArgs
    {
        public string SensorId { get; set; }
        public bool SamplingRateChanged { get; set; }
        public bool PgaConfigChanged { get; set; }
        public string NewPgaMode { get; set; }
        public double NewPgaGain { get; set; }
        public double NewSamplingRate { get; set; }

        public RemoteConfigurationChangedEventArgs (bool adcChanged, bool pgaChanged)
        {
            SamplingRateChanged = adcChanged;
            PgaConfigChanged = pgaChanged;
        }
    }
}
