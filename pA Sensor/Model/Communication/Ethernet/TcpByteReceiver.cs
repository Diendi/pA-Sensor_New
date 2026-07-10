using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace pA_Sensor.Model.Communication.Ethernet
{
    public sealed class TcpByteReceiver : IDisposable
    {
        private const int BufferSize = 256 * 1024;
        private const int SocketReceiveBufferSize = 4 * 1024 * 1024;
        // FIX: was 'true' with FixedListenAddress = 192.168.1.1, which caused
        // the listener to fail silently on machines not assigned that IP.
        // Binding to IPAddress.Any works on every network configuration.
        private const bool useFixedListenAddress = false;
        private static readonly IPAddress FixedListenAddress = IPAddress.Parse("192.168.1.1");

        private readonly int _port;
        private TcpListener _listener;
        private TcpClient _client;

        public event Action<byte[], int> BytesReceived;
        public event Action<IPEndPoint> ClientConnected;
        public event Action<(int current, int maximum)> BufferUpdated;
        public event Action<string> Status;
        public event Action<Exception> Error;

        private CancellationTokenSource _cts;
        private Task _loop = Task.CompletedTask;

        public TcpByteReceiver (int port)
        {
            _port = port;
        }

        public Task StartAsync (CancellationToken cancellationToken)
        {
            if (_listener != null)
                return Task.CompletedTask;

            _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            var listenAddress = useFixedListenAddress ? FixedListenAddress : IPAddress.Any;
            _listener = new TcpListener(listenAddress, _port);
            _listener.Server.ReceiveBufferSize = SocketReceiveBufferSize;
            _listener.Start();

            Status?.Invoke($"TCP listening on {listenAddress}:{_port}.");
            _loop = Task.Run(() => RunAsync(_cts.Token), _cts.Token);
            return Task.CompletedTask;
        }

        public async Task StopAsync ()
        {
            try { _cts?.Cancel(); } catch { }
            try { _client?.Close(); } catch { }
            try { _listener?.Stop(); } catch { }
            try { await _loop.ConfigureAwait(false); } catch { }

            _client = null;
            _listener = null;
        }

        public async Task SendAsync (byte[] payload)
        {
            if (payload == null || payload.Length == 0 || _client == null)
                return;

            var stream = _client.GetStream();
            await stream.WriteAsync(payload, 0, payload.Length).ConfigureAwait(false);
        }

        private async Task RunAsync (CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    _client = await _listener.AcceptTcpClientAsync().ConfigureAwait(false);
                    _client.NoDelay = true;
                    _client.ReceiveBufferSize = SocketReceiveBufferSize;

                    var remoteEndPoint = _client.Client.RemoteEndPoint as IPEndPoint;
                    Status?.Invoke($"TCP client connected: {remoteEndPoint}");
                    ClientConnected?.Invoke(remoteEndPoint);

                    using (var stream = _client.GetStream())
                    {
                        var buffer = new byte[BufferSize];

                        while (!cancellationToken.IsCancellationRequested)
                        {
                            int numberOfBytes = await stream.ReadAsync(buffer, 0, buffer.Length, cancellationToken).ConfigureAwait(false);
                            if (numberOfBytes == 0)
                                break;

                            BufferUpdated?.Invoke((numberOfBytes, BufferSize));
                            BytesReceived?.Invoke(buffer, numberOfBytes);
                        }
                    }

                    Status?.Invoke("TCP client disconnected.");
                }
                catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested) { }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    if (!cancellationToken.IsCancellationRequested)
                        Error?.Invoke(ex);
                }
                finally
                {
                    try { _client?.Close(); } catch { }
                    _client = null;
                }
            }
        }

        public void Dispose ()
        {
            StopAsync().GetAwaiter().GetResult();
            _cts?.Dispose();
        }
    }
}
