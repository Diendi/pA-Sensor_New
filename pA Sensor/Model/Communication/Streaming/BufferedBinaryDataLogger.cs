using System;
using System.Collections.Concurrent;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace pA_Sensor.Model.Communication.Streaming
{
    /// <summary>
    /// Drains the log queue and writes raw bytes sequentially to a binary
    /// file using a large FileStream buffer (default 1 MB).  The worker
    /// runs on a dedicated background thread so that disk I/O latency
    /// never propagates back to the acquisition path.
    ///
    /// File format: contiguous raw byte blocks, no headers.  Each block
    /// corresponds to one RawDataBlock.Buffer in arrival order.  The
    /// caller is responsible for encoding/sample-width conventions.
    /// </summary>
    public sealed class BufferedBinaryDataLogger : IDisposable
    {
        private readonly BlockingCollection<RawDataBlock> _queue;
        private readonly string _filePath;
        private readonly int    _fileBufferSize;

        private CancellationTokenSource _cts;
        private Task _worker = Task.CompletedTask;

        /// <summary>Raised after each flush with the cumulative byte count.</summary>
        public event Action<long>      BytesWritten;

        /// <summary>Raised with informational status messages.</summary>
        public event Action<string>    Status;

        /// <summary>Raised when an unhandled exception occurs in the worker.</summary>
        public event Action<Exception> Error;

        /// <param name="queue">AcquisitionPipeline.LogQueue</param>
        /// <param name="filePath">Full path of the output binary file.</param>
        /// <param name="fileBufferSize">FileStream buffer in bytes (default 1 MB).</param>
        public BufferedBinaryDataLogger(
            BlockingCollection<RawDataBlock> queue,
            string filePath,
            int fileBufferSize = 1024 * 1024)
        {
            _queue          = queue          ?? throw new ArgumentNullException(nameof(queue));
            _filePath       = filePath       ?? throw new ArgumentNullException(nameof(filePath));
            _fileBufferSize = fileBufferSize;
        }

        public Task StartAsync(CancellationToken cancellationToken)
        {
            _cts    = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _worker = Task.Run(() => Run(_cts.Token), _cts.Token);
            return Task.CompletedTask;
        }

        private void Run(CancellationToken cancellationToken)
        {
            try
            {
                string dir = Path.GetDirectoryName(_filePath);
                if (!string.IsNullOrWhiteSpace(dir))
                    Directory.CreateDirectory(dir);

                using (var fs = new FileStream(
                    _filePath,
                    FileMode.Create,
                    FileAccess.Write,
                    FileShare.Read,
                    _fileBufferSize,
                    FileOptions.SequentialScan))
                {
                    long total = 0;
                    Status?.Invoke($"Binary logger started: {_filePath}");

                    foreach (var block in _queue.GetConsumingEnumerable(cancellationToken))
                    {
                        fs.Write(block.Buffer, 0, block.Length);
                        total += block.Length;
                        BytesWritten?.Invoke(total);
                    }

                    fs.Flush();
                    Status?.Invoke($"Binary logger finished. Total bytes written: {total:N0}");
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Error?.Invoke(ex);
            }
        }

        public async Task StopAsync()
        {
            try { _cts?.Cancel(); }              catch { }
            try { await _worker.ConfigureAwait(false); } catch { }
        }

        public void Dispose()
        {
            StopAsync().GetAwaiter().GetResult();
            _cts?.Dispose();
        }
    }
}
