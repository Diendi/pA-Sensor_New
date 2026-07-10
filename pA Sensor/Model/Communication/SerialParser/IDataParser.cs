using pA_Sensor.Model.Interfaces;
using System;

namespace pA_Sensor.Model.Communication.SerialParser
{
    public interface IDataParser
    {
        event EventHandler<MeasurementDataEventArgs> OnDataParsed;
        event EventHandler<AmountOfMeasurementsChangedEventArgs> OnAmountOfMeasurementsChanged;
        /// <summary>
        /// Parse a byte stream from the serial buffer.
        /// </summary>
        /// <param name="buffer">Incoming byte buffer</param>
        /// <param name="sessionGuid">Session ID for the current measurement session</param>
        void ParseBytes (byte[] buffer, Guid sessionGuid);

        /// <summary>
        /// Clears the internal buffer of leftover bytes.
        /// </summary>
        void ClearBuffer (bool resetNumberOfMeasurements = false);
    }

    /// <summary>
    /// EventArgs for the OnAmountOfMeasurementsChanged event.
    /// </summary>
    public class AmountOfMeasurementsChangedEventArgs : EventArgs
    {
        public int PreviousAmount { get; }
        public int NewAmount { get; }

        public AmountOfMeasurementsChangedEventArgs (int previousAmount, int newAmount)
        {
            PreviousAmount = previousAmount;
            NewAmount = newAmount;
        }
    }

    /// <summary>
    /// EventArgs for the OnDataParsed event.
    /// </summary>
    public class MeasurementDataEventArgs : EventArgs, IHasSessionGuid
    {
        public ReadOnlyMemory<ushort>[] Measurements { get; }
        public int NumberOfMeasurements { get; }
        public Guid SessionGuid { get; }
        public int? SensorId { get; }
        public StatusDataEventArgs StatusArgs { get; }
        public ulong? SampleCounterStart { get; }
        public uint? SampleRateHz { get; }




        public MeasurementDataEventArgs (ReadOnlyMemory<ushort>[] measurements, int numberOfMeasurements, Guid sessionId, int? sensorId, StatusDataEventArgs statusArgs = null, ulong? sampleCounterStart = null, uint? sampleRateHz = null)
        {
            Measurements = measurements;
            NumberOfMeasurements = numberOfMeasurements;
            this.SessionGuid = sessionId;
            SensorId = sensorId;
            StatusArgs = statusArgs;
            SampleCounterStart = sampleCounterStart;
            SampleRateHz = sampleRateHz;
        }
    }

    public class StatusDataEventArgs : EventArgs
    {
        public Status? StatusChange { get; }
        public int? StatusValue { get; }

        public StatusDataEventArgs (Status? statusChange, int? statusValue)
        {
            StatusChange = statusChange;
            if (statusChange == null)
            {
                StatusChange = Status.None;
            }
            StatusValue = statusValue;
        }

    }

    public enum Status
    {
        None,
        Sync,
        Frequency,
        Gain
    }
}
