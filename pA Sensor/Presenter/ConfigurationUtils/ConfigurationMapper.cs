using System.Collections.Generic;
using System.Linq;

namespace pA_Sensor.Presenter.ConfigurationUtils
{
    // --- ENUMS FOR TYPE SAFETY ---
    public enum InputType { DC, AC }
    public enum VoltageInputConfiguration { Direct, Divider280MOhm, HVDCLabMonitor, WillMeasurement }
    public enum PGAMode { UnityGain, Manual, Auto }
    public enum CurrentRange { None, Range33nA, Range330nA, Range3_3uA }
    public enum CalibratedSensors { None, Sensor1, Sensor2 }
    public enum MeasurementType { Current, Voltage, PowerSupply }
    public enum PlotType { Default, Average }

    // Standard values for the Sensor Configuration
    public static class StandardSensorConfig
    {
        public const CalibratedSensors DefaultCalibratedSensor = CalibratedSensors.None;
        public const int DefaultSamplingRate = 400000; // 400 kSps
        public const InputType DefaultInputType = InputType.AC;
        public const CurrentRange DefaultCurrentRange = CurrentRange.Range330nA; // 330 nA
        public const VoltageInputConfiguration DefaultVoltInputConfig = VoltageInputConfiguration.Direct;
        public const PGAMode DefaultPGAMode = PGAMode.UnityGain;
        public const int DefaultPGAGain = 1; // Only necessary when DefaultPGAMode is not UnityGain
    }

    public class ConfigurationMapper
    {
        // --- UI Option Dictionaries ---
        public static readonly Dictionary<string, double> SamplingRateOptions = new Dictionary<string, double>
        {
            { "400 kSps", 400_000.0 },
            { "12.5 kSps", 12_500.0 },
            { "6.25 kSps", 6_250.0 },
            { "3.125 kSps", 3_125.0 },
            { "1.5625 kSps", 1_562.5 },
            { "781.25 Sps", 781.25 }
        };

        public static readonly Dictionary<string, PGAMode> PGAModeOptions = new Dictionary<string, PGAMode>
        {
            { "Unity Gain", PGAMode.UnityGain },
            { "Manual", PGAMode.Manual },
            { "Auto", PGAMode.Auto }
        };

        public static readonly Dictionary<string, InputType> InputTypeOptions = new Dictionary<string, InputType>
        {
            { "DC", InputType.DC },
            { "AC", InputType.AC }
        };

        public static readonly Dictionary<string, VoltageInputConfiguration> VoltInputConfigOptions = new Dictionary<string, VoltageInputConfiguration>
        {
            { "Direct", VoltageInputConfiguration.Direct },
            { "280 MΩ Divider", VoltageInputConfiguration.Divider280MOhm },
            { "HVDCLab Monitor", VoltageInputConfiguration.HVDCLabMonitor },
            { "Will Measurement", VoltageInputConfiguration.WillMeasurement }
        };

        // Mapping for display strings by InputType and CurrentRange
        public static readonly Dictionary<InputType, Dictionary<CurrentRange, string>> CurrentRangeDisplayStrings =
            new Dictionary<InputType, Dictionary<CurrentRange, string>>
            {
                [InputType.DC] = new Dictionary<CurrentRange, string>
                {
                    { CurrentRange.None, "1: n.A." },
                    { CurrentRange.Range33nA, "2: 33 nA" },
                    { CurrentRange.Range330nA, "3: 330 nA" },
                    { CurrentRange.Range3_3uA, "4: 3.3 uA" }
                },
                [InputType.AC] = new Dictionary<CurrentRange, string>
                {
                    { CurrentRange.None, "1: n.A." },
                    { CurrentRange.Range33nA, "2: ±16.5 nA" },
                    { CurrentRange.Range330nA, "3: ±165 nA" },
                    { CurrentRange.Range3_3uA, "4: ±1.65 uA" }
                }
            };

        public static readonly Dictionary<InputType, Dictionary<CurrentRange, double[]>> CurrentLimits =
            new Dictionary<InputType, Dictionary<CurrentRange, double[]>>
            {
                [InputType.DC] = new Dictionary<CurrentRange, double[]>
                {
                    { CurrentRange.None, new double[] {0, 0}  },
                    { CurrentRange.Range33nA, new double[] {0, 33E-9}  },
                    { CurrentRange.Range330nA, new double[] {0, 330E-9}  },
                    { CurrentRange.Range3_3uA, new double[] {0, 3.3E-6}  }
                },
                [InputType.AC] = new Dictionary<CurrentRange, double[]>
                {
                    { CurrentRange.None, new double[] {0, 0}  },
                    { CurrentRange.Range33nA, new double[] {-16.5E-9, 16.5E-9 }  },
                    { CurrentRange.Range330nA, new double[] {-165E-9, 165E-9 }},
                    { CurrentRange.Range3_3uA, new double[] {-1.65E-6, 1.65E-6 } }
                }
            };


        public static readonly Dictionary<CurrentRange, double> RgOptions =
            new Dictionary<CurrentRange, double>
                {
                    { CurrentRange.None, 1 }, // No current measurement, 1 Ohm (dummy value)
                    { CurrentRange.Range33nA, 100e6 },  // 100 MOhm
                    { CurrentRange.Range330nA, 10e6 },   // 10 MOhm
                    { CurrentRange.Range3_3uA, 1e6 }     // 1 MOhm
                };

        public static readonly Dictionary<InputType, Dictionary<VoltageInputConfiguration, string>> VoltMeasRangeOptions =
            new Dictionary<InputType, Dictionary<VoltageInputConfiguration, string>>
            {
                [InputType.DC] = new Dictionary<VoltageInputConfiguration, string>
                {
                    { VoltageInputConfiguration.Direct, "360 V" },
                    { VoltageInputConfiguration.Divider280MOhm, "100 kV" },
                    { VoltageInputConfiguration.HVDCLabMonitor, "999 kV" },
                    { VoltageInputConfiguration.WillMeasurement, "1 kV" }
                },
                [InputType.AC] = new Dictionary<VoltageInputConfiguration, string>
                {
                    { VoltageInputConfiguration.Direct, "±360 V" },
                    { VoltageInputConfiguration.Divider280MOhm, "±100 kV" },
                    { VoltageInputConfiguration.HVDCLabMonitor, "±999 kV" },
                    { VoltageInputConfiguration.WillMeasurement, "±1 kV" }
                }
            };

        public static readonly Dictionary<InputType, Dictionary<VoltageInputConfiguration, double[]>> VoltageLimits =
            new Dictionary<InputType, Dictionary<VoltageInputConfiguration, double[]>>
            {
                [InputType.DC] = new Dictionary<VoltageInputConfiguration, double[]>
                {
                    { VoltageInputConfiguration.Direct, new double[] {0, 360} },
                    { VoltageInputConfiguration.Divider280MOhm, new double[] {0, 100_000} },
                    { VoltageInputConfiguration.HVDCLabMonitor, new double[] {0, 999_000} },
                    { VoltageInputConfiguration.WillMeasurement, new double[] {0, 1000} }
                },
                [InputType.AC] = new Dictionary<VoltageInputConfiguration, double[]>
                {
                    { VoltageInputConfiguration.Direct, new double[] {-360, 360} },
                    { VoltageInputConfiguration.Divider280MOhm, new double[] {-100_000, 100_000} },
                    { VoltageInputConfiguration.HVDCLabMonitor, new double[] {-999_000, 999_000} },
                    { VoltageInputConfiguration.WillMeasurement, new double[] {-1000, 1000} }
                }
            };

        public static readonly Dictionary<string, double> PGAGainOptions = new Dictionary<string, double>
        {
            { "0", 0 },
            { "1", 1 },
            { "2", 2 },
            { "5", 5 },
            { "10", 10 },
            { "20", 20 },
            { "50", 50 },
            { "100", 100 }
        };

        public static readonly Dictionary<string, CalibratedSensors> CalibrationOptions = new Dictionary<string, CalibratedSensors>
        {
            { "None", CalibratedSensors.None },
            { "Sensor 1", CalibratedSensors.Sensor1 },
            { "Sensor 2", CalibratedSensors.Sensor2 }
        };

        // --- Calibration Factors ---

        public static readonly Dictionary<CalibratedSensors, Dictionary<CurrentRange, double>> CurrentCalibrationFactors =
            new Dictionary<CalibratedSensors, Dictionary<CurrentRange, double>>
            {
                [CalibratedSensors.None] = new Dictionary<CurrentRange, double>
                {
                    { CurrentRange.None, 1 },
                    { CurrentRange.Range33nA, 1 },
                    { CurrentRange.Range330nA, 1 },
                    { CurrentRange.Range3_3uA, 1 }
                },
                [CalibratedSensors.Sensor1] = new Dictionary<CurrentRange, double>
                {
                    { CurrentRange.None, 1 },
                    { CurrentRange.Range33nA, 0.994018 },
                    { CurrentRange.Range330nA, 1.000348 },
                    { CurrentRange.Range3_3uA, 0.999032 }
                },
                [CalibratedSensors.Sensor2] = new Dictionary<CurrentRange, double>
                {
                    { CurrentRange.None, 1 },
                    { CurrentRange.Range33nA, 0.987819 },
                    { CurrentRange.Range330nA, 1.000477 },
                    { CurrentRange.Range3_3uA, 1.000133 }
                }
            };

        public static readonly Dictionary<CalibratedSensors, Dictionary<VoltageInputConfiguration, double>> VoltageCalibrationFactors =
            new Dictionary<CalibratedSensors, Dictionary<VoltageInputConfiguration, double>>
            {
                [CalibratedSensors.None] = new Dictionary<VoltageInputConfiguration, double>
                {
                    { VoltageInputConfiguration.Direct, 1 },
                    { VoltageInputConfiguration.Divider280MOhm, 1 },
                    { VoltageInputConfiguration.HVDCLabMonitor, 1 },
                    { VoltageInputConfiguration.WillMeasurement, 1 }
                },
                [CalibratedSensors.Sensor1] = new Dictionary<VoltageInputConfiguration, double> // TODO: Implement actual calibration factors for Sensor1
                {
                    { VoltageInputConfiguration.Direct, 1.002387 },
                    { VoltageInputConfiguration.Divider280MOhm, 1.002387 },
                    { VoltageInputConfiguration.HVDCLabMonitor, 1.002387 },
                    { VoltageInputConfiguration.WillMeasurement, 1.002387 }
                },
                [CalibratedSensors.Sensor2] = new Dictionary<VoltageInputConfiguration, double> // TODO: Implement actual calibration factors for Sensor2
                {
                    { VoltageInputConfiguration.Direct, 1.001495 },
                    { VoltageInputConfiguration.Divider280MOhm, 1.001495 },
                    { VoltageInputConfiguration.HVDCLabMonitor, 1.001495 },
                    { VoltageInputConfiguration.WillMeasurement, 1.001495 }
                }
            };

        /// <summary>
        /// Get the display string for a given InputType and CurrentRange.
        /// </summary>
        public static string GetCurrentRangeDisplay (InputType inputType, CurrentRange range)
        {
            if (CurrentRangeDisplayStrings.TryGetValue(inputType, out var dict) && dict.TryGetValue(range, out var str))
                return str;
            return range.ToString();
        }

        /// <summary>
        /// Get the CurrentRange enum value from a display string.
        /// Returns CurrentRange.None if not found.
        /// </summary>
        public static CurrentRange GetCurrentRangeFromString (string display)
        {
            foreach (var inputType in CurrentRangeDisplayStrings.Keys)
            {
                var dict = CurrentRangeDisplayStrings[inputType];
                foreach (var kvp in dict)
                {
                    if (kvp.Value == display)
                        return kvp.Key;
                }
            }
            return CurrentRange.None;
        }

        /// <summary>
        /// Get all display strings for a given InputType (for populating UI).
        /// </summary>
        public static IEnumerable<string> GetAllCurrentRangeDisplayStrings (InputType inputType)
        {
            if (CurrentRangeDisplayStrings.TryGetValue(inputType, out var dict))
                return dict.Values;
            return Enumerable.Empty<string>();
        }
    }

    public static class PlotIDMapper
    {
        public static Dictionary<MeasurementType, string> SubPlotIds = new Dictionary<MeasurementType, string> // This is also the y-label and the signal name for default plots
        {

            { MeasurementType.Current, "Current [A]" },
            { MeasurementType.Voltage, "Voltage [V]" },
            { MeasurementType.PowerSupply, "Power Supply Voltage [V]" }
        };

        public static Dictionary<MeasurementType, Dictionary<PlotType, string>> SignalIds = // This is also the name displayed in the legend (for default, the SubPlotId is used instead)
            new Dictionary<MeasurementType, Dictionary<PlotType, string>>
            {

                [MeasurementType.Current] = new Dictionary<PlotType, string>
                {
                    { PlotType.Default, "default" },
                    { PlotType.Average, "Average Current" }
                },

                [MeasurementType.Voltage] = new  Dictionary<PlotType, string>
                {
                    { PlotType.Default, "default" },
                    { PlotType.Average, "Average Voltage" }
                },

                [MeasurementType.PowerSupply] = new Dictionary<PlotType, string>
                {
                    { PlotType.Default, "Power Supply Voltage" },
                    { PlotType.Average, "Not Available" }
                }
            };
    }
}
