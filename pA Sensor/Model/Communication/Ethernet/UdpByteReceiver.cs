using System;
using System.Net;
using System.Net.Sockets;
using System.Threading;
using System.Threading.Tasks;

namespace pA_Sensor.Model.Communication.Ethernet
{
    public sealed class UdpByteReceiver : IDisposable
    {
        private const int MaxDatagramSize = 65507;

        private readonly int _port;
        private readonly object _syncRoot = new object();

        private UdpClient _udpClient;
        private IPEndPoint _activeRemoteEndPoint;
        private CancellationTokenSource _cts;
        private Task _loop = Task.CompletedTask;

        public event Action<byte[], int, IPEndPoint> BytesReceived;
        public event Action<IPEndPoint> ActiveClientChanged;
        public event Action<(int current, int maximum)> BufferUpdated;
        public event Action<string> Status;
        public event Action<Exception> Error;

        public UdpByteReceiver (int port)
        {
            _port = port;
        }

        public string ActiveClientDisplay
        {
            get
            {
                lock (_syncRoot)
                {
                    return _activeRemoteEndPoint?.ToString();
                }
            }
        }

        public Task StartAsync (CancellationToken cancellationToken)
        {
            if (_udpClient != null)
                return Task.CompletedTask;

            _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _udpClient = new UdpClient(_port);
            _udpClient.Client.ReceiveTimeout = 1000;

            Status?.Invoke($"UDP listening on {_port}.");
            _loop = Task.Run(() => Run(_cts.Token), _cts.Token);

            return Task.CompletedTask;
        }

        public async Task StopAsync ()
        {
            try
            {
                _cts?.Cancel();
            }
            catch
            {
            }

            try
            {
                _udpClient?.Close();
            }
            catch
            {
            }

            try
            {
                await _loop.ConfigureAwait(false);
            }
            catch
            {
            }

            lock (_syncRoot)
            {
                _activeRemoteEndPoint = null;
            }

            _udpClient?.Dispose();
            _udpClient = null;
        }

        public async Task SendAsync (byte[] payload)
        {
            if (payload == null || payload.Length == 0)
                return;

            UdpClient udpClient = _udpClient;
            IPEndPoint target;
            lock (_syncRoot)
            {
                target = _activeRemoteEndPoint;
            }

            if (udpClient == null || target == null)
                return;

            await udpClient.SendAsync(payload, payload.Length, target).ConfigureAwait(false);
        }

        private void Run (CancellationToken cancellationToken)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                try
                {
                    var remoteEndPoint = new IPEndPoint(IPAddress.Any, 0);
                    byte[] datagram = _udpClient.Receive(ref remoteEndPoint);
                    if (datagram == null || datagram.Length == 0)
                        continue;

                    if (!TryAcceptSender(remoteEndPoint))
                        continue;

                    BufferUpdated?.Invoke((datagram.Length, MaxDatagramSize));
                    BytesReceived?.Invoke(datagram, datagram.Length, remoteEndPoint);
                }
                catch (SocketException ex) when (ex.SocketErrorCode == SocketError.TimedOut)
                {
                    // FIX: reset the active endpoint on timeout so the receiver
                    // can re-lock to the sender after a transient network interruption.
                    // Previously the stale endpoint was kept, silently dropping all
                    // incoming packets until the application was restarted.
                    lock (_syncRoot)
                    {
                        _activeRemoteEndPoint = null;
                    }
                    Status?.Invoke("UDP receive timeout — endpoint reset, waiting for new sender.");
                    continue;
                }
                catch (ObjectDisposedException) when (cancellationToken.IsCancellationRequested)
                {
                    break;
                }
                catch (SocketException ex) when (cancellationToken.IsCancellationRequested)
                {
                    Error?.Invoke(ex);
                    break;
                }
                catch (Exception ex)
                {
                    Error?.Invoke(ex);
                }
            }
        }

        private bool TryAcceptSender (IPEndPoint remoteEndPoint)
        {
            bool isNewClient = false;
            bool endpointChanged = false;

            lock (_syncRoot)
            {
                if (_activeRemoteEndPoint == null)
                {
                    _activeRemoteEndPoint = remoteEndPoint;
                    isNewClient = true;
                }
                else if (!_activeRemoteEndPoint.Address.Equals(remoteEndPoint.Address))
                {
                    return false;
                }
                else if (_activeRemoteEndPoint.Port != remoteEndPoint.Port)
                {
                    _activeRemoteEndPoint = remoteEndPoint;
                    endpointChanged = true;
                }
            }

            if (isNewClient || endpointChanged)
            {
                Status?.Invoke($"UDP sender locked to {remoteEndPoint}.");
                ActiveClientChanged?.Invoke(remoteEndPoint);
            }

            return true;
        }

        public void Dispose ()
        {
            StopAsync().GetAwaiter().GetResult();
            _cts?.Dispose();
        }
    }
}
