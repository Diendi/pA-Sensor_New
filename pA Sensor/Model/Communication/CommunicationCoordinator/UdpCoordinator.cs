using pA_Sensor.Model.Communication.Ethernet;
using pA_Sensor.Model.Communication.SerialParser;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace pA_Sensor.Model.Communication.CommunicationCoordinator
{
    public sealed class UdpCoordinator : ICommunicationCoordinator, IDisposable
    {
        private const string DefaultSensorId = "udp-1";

        private readonly IDataParser _parser;
        private readonly int _port;
        private UdpByteReceiver _receiver;
        private Guid _sessionGuid = Guid.NewGuid();

        public event EventHandler<DataParsedEventArgs> OnDataParsed;
        public event EventHandler<SensorConfigChangedEventArgs> OnSensorsChanged;
        public event EventHandler<string[]> OnOpenPortsChanged;
        public event EventHandler<BufferUpdatedEventArgs> OnBufferUpdated;

        public UdpCoordinator (int port, IDataParser parser)
        {
            _port = port;
            _parser = parser ?? throw new ArgumentNullException(nameof(parser));

            _parser.OnDataParsed += (sender, args) =>
            {
                OnDataParsed?.Invoke(this, new DataParsedEventArgs(args, DefaultSensorId));
            };

            _parser.OnAmountOfMeasurementsChanged += (sender, args) =>
            {
                OnSensorsChanged?.Invoke(
                    this,
                    new SensorConfigChangedEventArgs(new Dictionary<string, int> { [DefaultSensorId] = args.NewAmount })
                );
            };
        }

        public string[] GetAvailablePorts ()
        {
            return new[] { $"UDP:{_port}" };
        }

        public void Open (string adress, int portOrBaudRate)
        {
            if (_receiver != null)
                return;

            _receiver = new UdpByteReceiver(_port);
            _receiver.BytesReceived += Receiver_BytesReceived;
            _receiver.ActiveClientChanged += Receiver_ActiveClientChanged;
            _receiver.BufferUpdated += Receiver_BufferUpdated;
            _receiver.StartAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        public void Close (string adress)
        {
            if (_receiver == null)
                return;

            _receiver.BytesReceived -= Receiver_BytesReceived;
            _receiver.ActiveClientChanged -= Receiver_ActiveClientChanged;
            _receiver.BufferUpdated -= Receiver_BufferUpdated;
            _receiver.StopAsync().GetAwaiter().GetResult();
            _receiver.Dispose();
            _receiver = null;

            _parser.ClearBuffer(true);
            OnSensorsChanged?.Invoke(this, new SensorConfigChangedEventArgs(new Dictionary<string, int>()));
            OnOpenPortsChanged?.Invoke(this, Array.Empty<string>());
            OnBufferUpdated?.Invoke(this, new BufferUpdatedEventArgs(new Dictionary<string, (int, int)>()));
        }

        public void SendData (string sensorId, string data)
        {
            if (_receiver == null || string.IsNullOrEmpty(data))
                return;

            byte[] payload = Encoding.ASCII.GetBytes(data);
            _receiver.SendAsync(payload).GetAwaiter().GetResult();
        }

        public void UpdateAllSessionGuids (Guid sessionGuid)
        {
            _sessionGuid = sessionGuid;
        }

        public void SyncAllSensors (Guid sessionGuid)
        {
            _sessionGuid = sessionGuid;
        }

        private void Receiver_BytesReceived (byte[] buffer, int numberOfBytes, System.Net.IPEndPoint remoteEndPoint)
        {
            if (numberOfBytes <= 0)
                return;

            byte[] payload = new byte[numberOfBytes];
            Buffer.BlockCopy(buffer, 0, payload, 0, numberOfBytes);
            _parser.ParseBytes(payload, _sessionGuid);
        }

        private void Receiver_ActiveClientChanged (System.Net.IPEndPoint remoteEndPoint)
        {
            OnOpenPortsChanged?.Invoke(this, new[] { $"UDP:{remoteEndPoint}" });
        }

        private void Receiver_BufferUpdated ((int current, int maximum) values)
        {
            OnBufferUpdated?.Invoke(
                this,
                new BufferUpdatedEventArgs(new Dictionary<string, (int, int)> { [DefaultSensorId] = values })
            );
        }

        public void Dispose ()
        {
            Close(string.Empty);
        }
    }
}
