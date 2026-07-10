namespace pA_Sensor.Presenter.ConfigurationUtils
{
    public class UserInputDTO
    {
        public string SensorId { get; set; }  // Unique identifier for the sensor, used internally
        public string SensorName { get; set; } // Name of the sensor, used for display purposes and defines log file name

        // Use string properties for configuration options
        public string InputType { get; set; } // Input type as a string
        public string VoltInput { get; set; } // Voltage input type as a string
        public string CurrRange { get; set; } // Current range as a string
        public string PGAMode { get; set; } // PGA mode as a string
        public string PGAGain { get; set; } // PGA gain as a string
        public int SamplingRate { get; set; } // Sampling rate
        public string CalibratedSensor { get; set; } // Calibrated sensor as a string

        public bool IsNulled { get; set; } // Indicates if the sensor has been nulled
        public bool MeasuresVoltage { get; set; } // Helper variable to determine whether one or two plots are needed
        public double MaxPlotTime { get; set; } // Maximum time for the plot
        public double AveragingTime { get; set; } // Averaging time for the sensor

        public UserInputDTO () { }

        public UserInputDTO (UserInputDTO dto)
        {
            SensorId = dto.SensorId;
            SensorName = dto.SensorName;
            InputType = dto.InputType;
            VoltInput = dto.VoltInput;
            CurrRange = dto.CurrRange;
            PGAMode = dto.PGAMode;
            PGAGain = dto.PGAGain;
            SamplingRate = dto.SamplingRate;
            CalibratedSensor = dto.CalibratedSensor;
            IsNulled = dto.IsNulled;
            MeasuresVoltage = dto.MeasuresVoltage;
            MaxPlotTime = dto.MaxPlotTime;
            AveragingTime = dto.AveragingTime;
        }
        public override bool Equals (object obj)
        {
            return obj is UserInputDTO dto &&
                   SensorId == dto.SensorId &&
                   SensorName == dto.SensorName &&
                   InputType == dto.InputType &&
                   VoltInput == dto.VoltInput &&
                   CurrRange == dto.CurrRange &&
                   PGAMode == dto.PGAMode &&
                   PGAGain == dto.PGAGain &&
                   SamplingRate == dto.SamplingRate &&
                   CalibratedSensor == dto.CalibratedSensor &&
                   IsNulled == dto.IsNulled &&
                   MeasuresVoltage == dto.MeasuresVoltage &&
                   MaxPlotTime == dto.MaxPlotTime &&
                   AveragingTime == dto.AveragingTime;
        }
    }
}
