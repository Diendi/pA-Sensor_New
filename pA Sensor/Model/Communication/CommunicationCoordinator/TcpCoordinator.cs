using pA_Sensor.Model.Communication.Ethernet;
using pA_Sensor.Model.Communication.SerialParser;
using pA_Sensor.Model.Communication.Streaming;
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
        private const string DefaultSensorId  = "tcp-1";
        private const int    MaxQueuedChunks  = 256;

        // ── TCP receiver ──────────────────────────────────────────────────
        private readonly TcpByteReceiver _rx;

        // ── Parse pipeline (unchanged) ───────────────────────────────────
        private readonly IDataParser _parser;
        private readonly BlockingCollection<(byte[] chunk, Guid sessionGuid)> _parseQueue =
            new BlockingCollection<(byte[] chunk, Guid sessionGuid)>(
                new ConcurrentQueue<(byte[] chunk, Guid sessionGuid)>(), MaxQueuedChunks);
        private readonly CancellationTokenSource _parseCts = new CancellationTokenSource();
        private readonly Task _parseTask;
        private Guid _sessionGuid = Guid.NewGuid();

        // ── 400 kSps acquisition pipeline ────────────────────────────────
        private readonly AcquisitionPipeline      _acqPipeline;
        private readonly BufferedBinaryDataLogger  _binaryLogger;
        private readonly MinMaxDecimator           _decimator;
        private readonly CancellationTokenSource   _acqCts = new CancellationTokenSource();

        // ── Public events ────────────────────────────────────────────────
        public event EventHandler<DataParsedEventArgs>        OnDataParsed;
        public event EventHandler<SensorConfigChangedEventArgs> OnSensorsChanged;
        public event EventHandler<string[]>                   OnOpenPortsChanged;
        public event EventHandler<BufferUpdatedEventArgs>     OnBufferUpdated;

        /// <summary>
        /// Raised on the logger background thread with cumulative bytes written to disk.
        /// Marshal to the UI thread before updating labels.
        /// </summary>
        public event Action<long> OnRawBytesLogged;

        /// <summary>
        /// Raised on the decimator background thread with interleaved [min, max] display
        /// values.  Marshal to the UI thread before calling ScottPlot.
        /// Example WinForms usage:
        ///   coordinator.OnDecimatedSamplesReady += samples =>
        ///       plotControl.BeginInvoke(() => plotManager.UpdateSeries(...));
        /// </summary>
        public event Action<System.Collections.Generic.IReadOnlyList<double>> OnDecimatedSamplesReady;

        public TcpCoordinator(int port, IDataParser parser, string binaryLogPath = null)
        {
            _parser = parser ?? throw new ArgumentNullException(nameof(parser));
            _rx     = new TcpByteReceiver(port);

            // ── Acquisition pipeline ─────────────────────────────────────
            _acqPipeline  = new AcquisitionPipeline(capacity: 512);

            string logPath = binaryLogPath
                ?? System.IO.Path.Combine(
                    System.IO.Path.GetTempPath(),
                    $"pA_raw_{DateTime.UtcNow:yyyyMMdd_HHmmss}.bin");

            _binaryLogger = new BufferedBinaryDataLogger(_acqPipeline.LogQueue,     logPath);
            _decimator    = new MinMaxDecimator(         _acqPipeline.DisplayQueue, bytesPerSample: 2, samplesPerBucket: 256);

            _binaryLogger.BytesWritten += bytes  => OnRawBytesLogged?.Invoke(bytes);
            _binaryLogger.Error        += ex     => { /* propagate if desired */ };
            _decimator.DecimatedSamplesReady += samples => OnDecimatedSamplesReady?.Invoke(samples);
            _decimator.Error                 += ex => { };

            _acqPipeline.QueueOverflow += isLogQueue =>
            {
                // Overflow on either queue means the consumer is too slow.
                // Raise an error event so the UI can warn the user.
                string which = isLogQueue ? "logger" : "display";
                // You may wire this to your existing _rx.Error chain:
                // Error?.Invoke(new InvalidOperationException($"Acquisition queue overflow ({which})."));
            };

            // ── Parse pipeline (existing, unchanged) ─────────────────────
            _parseTask = Task.Run(() => ProcessParseQueue(_parseCts.Token));

            _parser.OnDataParsed += (sender, args) =>
            {
                OnDataParsed?.Invoke(this, new DataParsedEventArgs(args, DefaultSensorId));
            };

            _parser.OnAmountOfMeasurementsChanged += (sender, args) =>
            {
                OnSensorsChanged?.Invoke(
                    this,
                    new SensorConfigChangedEventArgs(
                        new Dictionary<string, int> { [DefaultSensorId] = args.NewAmount }));
            };

            // ── Byte received handler ─────────────────────────────────────
            // The receiver calls this on its background thread.
            // We copy the buffer into the parse queue (existing path) AND
            // publish it into the acquisition pipeline (new path).
            // Both operations are non-blocking (TryAdd) so the receiver
            // thread is never stalled by a slow consumer.
            _rx.BytesReceived += (buffer, numberOfBytes) =>
            {
                // --- Parse path (existing) ---
                var chunk = new byte[numberOfBytes];
                Buffer.BlockCopy(buffer, 0, chunk, 0, numberOfBytes);
                _parseQueue.TryAdd((chunk, _sessionGuid));   // was Add() — changed to TryAdd to avoid blocking

                // --- Acquisition pipeline (new) ---
                _acqPipeline.TryPublish(buffer, numberOfBytes);
            };

            _rx.ClientConnected += remoteEndPoint =>
            {
                OnOpenPortsChanged?.Invoke(this, new[] { $"TCP:{remoteEndPoint}" });
                OnSensorsChanged?.Invoke(
                    this,
                    new SensorConfigChangedEventArgs(
                        new Dictionary<string, int> { [DefaultSensorId] = 2 }));
            };

            _rx.BufferUpdated += values =>
            {
                OnBufferUpdated?.Invoke(
                    this,
                    new BufferUpdatedEventArgs(
                        new Dictionary<string, (int, int)> { [DefaultSensorId] = values }));
            };

            _rx.Status += _ => { };
            _rx.Error  += _ => { };
        }

        public async Task StartAsync(CancellationToken cancellationToken)
        {
            await _binaryLogger.StartAsync(_acqCts.Token).ConfigureAwait(false);
            await _decimator.StartAsync(_acqCts.Token).ConfigureAwait(false);
            await _rx.StartAsync(cancellationToken).ConfigureAwait(false);
        }

        public async Task StopAsync()
        {
            await _rx.StopAsync().ConfigureAwait(false);
            _acqPipeline.Complete();
            await _binaryLogger.StopAsync().ConfigureAwait(false);
            await _decimator.StopAsync().ConfigureAwait(false);
        }

        public string[] GetAvailablePorts() => new[] { "TCP:8080" };

        public void Open(string address, int portOrBaudRate)
        {
            _ = StartAsync(CancellationToken.None);
        }

        public void Close(string address)
        {
            _ = StopAsync();
            DrainParseQueue();
            _parser.ClearBuffer(true);
            OnSensorsChanged?.Invoke(
                this, new SensorConfigChangedEventArgs(new Dictionary<string, int>()));
            OnOpenPortsChanged?.Invoke(this, Array.Empty<string>());
            OnBufferUpdated?.Invoke(
                this, new BufferUpdatedEventArgs(new Dictionary<string, (int, int)>()));
        }

        public void SendData(string sensorId, string data)
        {
            if (string.IsNullOrEmpty(data)) return;
            _rx.SendAsync(Encoding.ASCII.GetBytes(data)).GetAwaiter().GetResult();
        }

        public void UpdateAllSessionGuids(Guid sessionGuid) => _sessionGuid = sessionGuid;
        public void SyncAllSensors      (Guid sessionGuid) => _sessionGuid = sessionGuid;

        private void ProcessParseQueue(CancellationToken cancellationToken)
        {
            try
            {
                foreach (var item in _parseQueue.GetConsumingEnumerable(cancellationToken))
                    _parser.ParseBytes(item.chunk, item.sessionGuid);
            }
            catch (OperationCanceledException) { }
        }

        private void DrainParseQueue()
        {
            while (_parseQueue.TryTake(out _)) { }
        }

        public void Dispose()
        {
            _rx?.Dispose();

            _parseCts.Cancel();
            _parseQueue.CompleteAdding();
            try { _parseTask.Wait(1000); } catch { }
            _parseQueue.Dispose();
            _parseCts.Dispose();

            _acqCts.Cancel();
            _acqPipeline?.Dispose();
            _binaryLogger?.Dispose();
            _decimator?.Dispose();
            _acqCts.Dispose();
        }
    }
}
