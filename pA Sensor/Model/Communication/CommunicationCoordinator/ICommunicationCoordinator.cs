using pA_Sensor.Model.Communication.SerialParser;
using System;
using System.Collections.Generic;

namespace pA_Sensor.Model.Communication.CommunicationCoordinator
{
    public interface ICommunicationCoordinator
    {
        string[] GetAvailablePorts ();

        void Open (string adress, int portOrBaudRate);

        void Close (string adress);

        void SendData (string sensorId, string data);

        void UpdateAllSessionGuids (Guid sessionGuid);
        void SyncAllSensors(Guid sessionGuid);

        event EventHandler<DataParsedEventArgs> OnDataParsed;

        event EventHandler<SensorConfigChangedEventArgs> OnSensorsChanged;

        event EventHandler<string[]> OnOpenPortsChanged;

        event EventHandler<BufferUpdatedEventArgs> OnBufferUpdated;

    }

    /// <summary>
    /// EventArgs for the OnDataParsed event. Contains the parsed data and the sensor ID.
    /// </summary>
    public class DataParsedEventArgs : EventArgs
    {
        public MeasurementDataEventArgs Data { get; }

        public string SensorId { get; }
        public DataParsedEventArgs (MeasurementDataEventArgs data, string sensorId)
        {
            Data = data;
            SensorId = sensorId;
        }
    }
    public class SensorConfigChangedEventArgs : EventArgs
    {
        public Dictionary<string, int> SensorIdToMeasurementCountMap { get; }
        public SensorConfigChangedEventArgs (Dictionary<string, int> sensorIdToMeasurementCountMap)
        {
            SensorIdToMeasurementCountMap = sensorIdToMeasurementCountMap;
        }
    }
    public class BufferUpdatedEventArgs : EventArgs
    {
        public Dictionary<string, (int, int)> ComBufferValues { get; }
        public BufferUpdatedEventArgs (Dictionary<string, (int, int)> comBufferValues)
        {
            ComBufferValues = comBufferValues;
        }
    }
}