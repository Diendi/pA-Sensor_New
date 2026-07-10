using System;
using System.Collections.Generic;

namespace pA_Sensor.Model.Communication.CommunicationCoordinator
{
    public sealed class NullCoordinator : ICommunicationCoordinator
    {
        public event EventHandler<DataParsedEventArgs> OnDataParsed;
        public event EventHandler<SensorConfigChangedEventArgs> OnSensorsChanged;
        public event EventHandler<string[]> OnOpenPortsChanged;
        public event EventHandler<BufferUpdatedEventArgs> OnBufferUpdated;

        public string[] GetAvailablePorts() => Array.Empty<string>();
        public void Open(string adress, int portOrBaudRate) { }
        public void Close(string adress) { }
        public void SendData(string sensorId, string data) { }
        public void UpdateAllSessionGuids(Guid sessionGuid) { }
        public void SyncAllSensors(Guid sessionGuid) { }
    }
}
