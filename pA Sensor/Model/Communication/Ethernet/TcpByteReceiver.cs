using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace pA_Sensor.Model.Communication.Ethernet
{
    public sealed class TcpByteReceiver : IDisposable
    {
        // ── tuneable constants ────────────────────────────────────────────────
        private const int BufferSize             = 256 * 1024;       // 256 KB read buffer
        private const int SocketReceiveBufferSize = 4 * 1024 * 1024; // 4 MB socket buffer
        private const int ReconnectDelayMs       = 100;              // back-off after disconnect

        // ── listen address ────────────────────────────────────────────────────
        // FIX #1: was bound to a fixed 192.168.1.1 – any PC without that exact
        // IP address never received a connection.  IPAddress.Any listens on
        // all available network interfaces including loopback, the Ethernet
        // adapter connected to the sensor, and any VPN/virtual adapters.
        // Change back to a fixed address only if strict interface isolation
        // is required AND the host IP has been verified.
        private static readonly IPAddress ListenAddress = IPAddress.Any;

        private readonly int _port;
        private TcpListener _listener;
        private TcpClient   _client;

        public event Action<byte[], int>            BytesReceived;
        public event Action<IPEndPoint>             ClientConnected;
        public event Action<(int current, int max)> BufferUpdated;
        public event Action<string>                 Status;
        public event Action<Exception>              Error;

        private CancellationTokenSource _cts;
        private Task _loop = Task.CompletedTask;

        public TcpByteReceiver(int port)
        {
            _port = port;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            if (_listener != null)
                return Task.CompletedTask;

            _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);

            _listener = new TcpListener(ListenAddress, _port);
            _listener.Server.ReceiveBufferSize = SocketReceiveBufferSize;
            _listener.Server.SetSocketOption(
                SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
            _listener.Start();

            Status?.Invoke($"TCP listening on {ListenAddress}:{_port}.");
            _loop = Task.Run(() => RunAsync(_cts.Token), _cts.Token);
            return Task.CompletedTask;
        }

        public async Task StopAsync()
        {
            try { _cts?.Cancel(); }                    catch { }
            try { _client?.Close(); }                  catch { }
            try { _listener?.Stop(); }                 catch { }
            try { await _loop.ConfigureAwait(false); } catch { }

            _client   = null;
            _listener = null;
        }

        public async Task SendAsync(byte[] payload)
        {
            if (payload == null || payload.Length == 0 || _client == null)
                return;

            try
            {
                var stream = _client.GetStream();
                await stream.WriteAsync(payload, 0, payload.Length).ConfigureAwait(false);
            }
            catch (Exception ex)
            {
                Error?.Invoke(ex);
            }
        }

        private async Task RunAsync(CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    Status?.Invoke("Waiting for TCP client...");
                    _client = await _listener
                        .AcceptTcpClientAsync()
                        .ConfigureAwait(false);

                    _client.NoDelay           = true;
                    _client.ReceiveBufferSize = SocketReceiveBufferSize;

                    var remoteEndPoint = _client.Client.RemoteEndPoint as IPEndPoint;
                    Status?.Invoke($"TCP client connected: {remoteEndPoint}");
                    ClientConnected?.Invoke(remoteEndPoint);

                    await ReceiveLoopAsync(_client, cancellationToken).ConfigureAwait(false);

                    Status?.Invoke("TCP client disconnected.");
                }
                catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested) { }
                catch (OperationCanceledException) { }
                catch (Exception ex)
                {
                    if (!cancellationToken.IsCancellationRequested)
                    {
                        Error?.Invoke(ex);
                        // FIX #3: back-off before accepting next client – prevents
                        // a tight exception loop after network errors.
                        await Task.Delay(ReconnectDelayMs, cancellationToken)
                                  .ConfigureAwait(false);
                    }
                }
                finally
                {
                    try { _client?.Close(); } catch { }
                    _client = null;
                }
            }
        }

        private async Task ReceiveLoopAsync(TcpClient client, CancellationToken cancellationToken)
        {
            // FIX #2: the read buffer is allocated once per connection.
            // Each chunk dispatched via BytesReceived is a fresh COPY so
            // downstream consumers (TcpCoordinator, AcquisitionPipeline) can
            // hold a reference safely while the next ReadAsync is in flight.
            var readBuffer = new byte[BufferSize];

            using (var stream = client.GetStream())
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    int bytesRead = await stream
                        .ReadAsync(readBuffer, 0, readBuffer.Length, cancellationToken)
                        .ConfigureAwait(false);

                    if (bytesRead == 0)
                        break; // graceful remote close

                    // Private copy – safe to pass across thread boundaries.
                    var copy = new byte[bytesRead];
                    Buffer.BlockCopy(readBuffer, 0, copy, 0, bytesRead);

                    BufferUpdated?.Invoke((bytesRead, BufferSize));
                    BytesReceived?.Invoke(copy, bytesRead);
                }
            }
        }

        public void Dispose()
        {
            StopAsync().GetAwaiter().GetResult();
            _cts?.Dispose();
        }
    }
}
