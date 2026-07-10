using System;
using System.Collections.Concurrent;

namespace pA_Sensor.Model.Communication.Streaming
{
    /// <summary>
    /// Fan-out hub between the TCP receiver and downstream consumers.
    ///
    /// Each incoming block is copied into two independent bounded queues:
    ///   - LogQueue   → BufferedBinaryDataLogger  (full resolution, disk write)
    ///   - DisplayQueue → MinMaxDecimator          (reduced, UI/plot update)
    ///
    /// Because each consumer owns its own queue, a slow logger cannot stall
    /// the display path and a slow plot refresh cannot stall disk writes.
    /// Both queues are bounded so that a sustained overload produces a
    /// visible overflow event rather than unbounded memory growth.
    /// </summary>
    public sealed class AcquisitionPipeline : IDisposable
    {
        private readonly BlockingCollection<RawDataBlock> _logQueue;
        private readonly BlockingCollection<RawDataBlock> _displayQueue;

        /// <summary>
        /// Raised when a published block could not be enqueued because one
        /// of the queues was full.  The boolean flag is true for the log
        /// queue overflow and false for the display queue overflow.
        /// </summary>
        public event Action<bool> QueueOverflow;

        public AcquisitionPipeline(int capacity = 512)
        {
            _logQueue     = new BlockingCollection<RawDataBlock>(capacity);
            _displayQueue = new BlockingCollection<RawDataBlock>(capacity);
        }

        /// <summary>Queue consumed by BufferedBinaryDataLogger.</summary>
        public BlockingCollection<RawDataBlock> LogQueue     => _logQueue;

        /// <summary>Queue consumed by MinMaxDecimator.</summary>
        public BlockingCollection<RawDataBlock> DisplayQueue => _displayQueue;

        /// <summary>
        /// Copies sourceBuffer[0..length) into two independent RawDataBlock
        /// instances and adds them to the respective queues.
        /// Returns true only when both enqueue operations succeed.
        /// </summary>
        public bool TryPublish(byte[] sourceBuffer, int length)
        {
            if (sourceBuffer == null || length <= 0)
                return false;

            var timestamp = DateTime.UtcNow;

            var logCopy = new byte[length];
            Buffer.BlockCopy(sourceBuffer, 0, logCopy, 0, length);

            var displayCopy = new byte[length];
            Buffer.BlockCopy(sourceBuffer, 0, displayCopy, 0, length);

            bool logOk     = _logQueue.TryAdd(new RawDataBlock(logCopy,     length, timestamp));
            bool displayOk = _displayQueue.TryAdd(new RawDataBlock(displayCopy, length, timestamp));

            if (!logOk)     QueueOverflow?.Invoke(true);
            if (!displayOk) QueueOverflow?.Invoke(false);

            return logOk && displayOk;
        }

        /// <summary>Signal both queues that no more items will be added.</summary>
        public void Complete()
        {
            try { _logQueue.CompleteAdding(); }     catch { }
            try { _displayQueue.CompleteAdding(); } catch { }
        }

        public void Dispose()
        {
            Complete();
            _logQueue.Dispose();
            _displayQueue.Dispose();
        }
    }
}
