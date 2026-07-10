using pA_Sensor.Model.Communication.Ethernet;
using pA_Sensor.Model.Communication.SerialParser;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace pA_Sensor.Model.Communication.CommunicationCoordinator
{
    public sealed class TcpCoordinator : ICommunicationCoordinator, IDisposable
    {
        private const string DefaultSensorId = "tcp-1";
        private const int MaxQueuedChunks = 256;

        private readonly TcpByteReceiver _rx;
        private readonly IDataParser _parser;
        private readonly BlockingCollection<(byte[] chunk, Guid sessionGuid)> _parseQueue =
            new BlockingCollection<(byte[] chunk, Guid sessionGuid)>(new ConcurrentQueue<(byte[] chunk, Guid sessionGuid)>(), MaxQueuedChunks);
        private readonly CancellationTokenSource _parseCts = new CancellationTokenSource();
        private readonly Task _parseTask;
        private Guid _sessionGuid = Guid.NewGuid();

        public event EventHandler<DataParsedEventArgs> OnDataParsed;
        public event EventHandler<SensorConfigChangedEventArgs> OnSensorsChanged;
        public event EventHandler<string[]> OnOpenPortsChanged;
        public event EventHandler<BufferUpdatedEventArgs> OnBufferUpdated;

        public TcpCoordinator (int port, IDataParser parser)
        {
            _parser = parser ?? throw new ArgumentNullException(nameof(parser));
            _rx = new TcpByteReceiver(port);
            _parseTask = Task.Run(() => ProcessParseQueue(_parseCts.Token));

            _parser.OnDataParsed += (sender, args) =>
            {
                OnDataParsed?.Invoke(this, new DataParsedEventArgs(args, DefaultSensorId));
            };

            _parser.OnAmountOfMeasurementsChanged += (sender, args) =>
            {
                OnSensorsChanged?.Invoke(
                    this,
                    new SensorConfigChangedEventArgs(new Dictionary<string, int> { [DefaultSensorId] = args.NewAmount }));
            };

            _rx.BytesReceived += (buffer, numberOfBytes) =>
            {
                var chunk = new byte[numberOfBytes];
                Buffer.BlockCopy(buffer, 0, chunk, 0, numberOfBytes);
                _parseQueue.Add((chunk, _sessionGuid));
            };

            _rx.ClientConnected += remoteEndPoint =>
            {
                OnOpenPortsChanged?.Invoke(this, new[] { $"TCP:{remoteEndPoint}" });
                OnSensorsChanged?.Invoke(
                    this,
                    new SensorConfigChangedEventArgs(new Dictionary<string, int> { [DefaultSensorId] = 2 }));
            };

            _rx.BufferUpdated += values =>
            {
                OnBufferUpdated?.Invoke(
                    this,
                    new BufferUpdatedEventArgs(new Dictionary<string, (int, int)> { [DefaultSensorId] = values }));
            };

            _rx.Status += _ => { };
            _rx.Error += _ => { };
        }

        public Task StartAsync (CancellationToken cancellationToken) => _rx.StartAsync(cancellationToken);
        public Task StopAsync () => _rx.StopAsync();

        public string[] GetAvailablePorts () => new[] { "TCP:8080" };

        public void Open (string adress, int portOrBaudRate)
        {
            _ = _rx.StartAsync(CancellationToken.None);
        }

        public void Close (string adress)
        {
            _ = _rx.StopAsync();
            DrainParseQueue();
            _parser.ClearBuffer(true);
            OnSensorsChanged?.Invoke(this, new SensorConfigChangedEventArgs(new Dictionary<string, int>()));
            OnOpenPortsChanged?.Invoke(this, Array.Empty<string>());
            OnBufferUpdated?.Invoke(this, new BufferUpdatedEventArgs(new Dictionary<string, (int, int)>()));
        }

        public void SendData (string sensorId, string data)
        {
            if (string.IsNullOrEmpty(data))
                return;

            _rx.SendAsync(Encoding.ASCII.GetBytes(data)).GetAwaiter().GetResult();
        }

        public void UpdateAllSessionGuids (Guid sessionGuid)
        {
            _sessionGuid = sessionGuid;
        }

        public void SyncAllSensors (Guid sessionGuid)
        {
            _sessionGuid = sessionGuid;
        }

        private void ProcessParseQueue (CancellationToken cancellationToken)
        {
            try
            {
                foreach (var item in _parseQueue.GetConsumingEnumerable(cancellationToken))
                {
                    _parser.ParseBytes(item.chunk, item.sessionGuid);
                }
            }
            catch (OperationCanceledException)
            {
            }
        }

        private void DrainParseQueue ()
        {
            while (_parseQueue.TryTake(out _))
            {
            }
        }

        public void Dispose ()
        {
            _rx?.Dispose();
            _parseCts.Cancel();
            _parseQueue.CompleteAdding();
            try { _parseTask.Wait(1000); } catch { }
            _parseQueue.Dispose();
            _parseCts.Dispose();
        }
    }
}
