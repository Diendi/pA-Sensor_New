using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace pA_Sensor.Model.Communication.Streaming
{
    /// <summary>
    /// Drains the display queue and emits min/max pairs per configurable
    /// sample bucket, reducing the full 400 kSps stream to a rate that a
    /// UI/ScottPlot control can consume without falling behind.
    ///
    /// Default: 256 samples per bucket → 400 000 / 256 ≈ 1562 display
    /// points per second, manageable at any refresh rate between 10–60 Hz.
    ///
    /// Each bucket produces two output values: [min, max].  The ScottPlot
    /// Signal renderer draws these as a filled envelope, preserving the
    /// visual shape of the waveform at any zoom level.
    ///
    /// Byte order: little-endian signed 16-bit integers (Int16) are
    /// assumed.  Adjust BytesPerSample and the Decimate() parser for
    /// other sample widths or encodings.
    /// </summary>
    public sealed class MinMaxDecimator : IDisposable
    {
        private readonly BlockingCollection<RawDataBlock> _queue;
        private readonly int _bytesPerSample;
        private readonly int _samplesPerBucket;

        private CancellationTokenSource _cts;
        private Task _worker = Task.CompletedTask;

        /// <summary>
        /// Raised on the decimator thread each time a block has been
        /// processed.  The list contains interleaved [min, max] pairs.
        /// Subscribe from the Presenter; dispatch to UI thread before
        /// calling ScottPlot methods.
        /// </summary>
        public event Action<IReadOnlyList<double>> DecimatedSamplesReady;

        public event Action<string>    Status;
        public event Action<Exception> Error;

        /// <param name="queue">AcquisitionPipeline.DisplayQueue</param>
        /// <param name="bytesPerSample">2 for Int16, 4 for Int32/float.</param>
        /// <param name="samplesPerBucket">Higher = fewer display points; lower = more detail.</param>
        public MinMaxDecimator(
            BlockingCollection<RawDataBlock> queue,
            int bytesPerSample   = 2,
            int samplesPerBucket = 256)
        {
            _queue            = queue            ?? throw new ArgumentNullException(nameof(queue));
            _bytesPerSample   = bytesPerSample;
            _samplesPerBucket = samplesPerBucket;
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
                Status?.Invoke("Display decimator started.");

                foreach (var block in _queue.GetConsumingEnumerable(cancellationToken))
                {
                    var result = Decimate(block.Buffer, block.Length);
                    if (result.Count > 0)
                        DecimatedSamplesReady?.Invoke(result);
                }
            }
            catch (OperationCanceledException) { }
            catch (Exception ex)
            {
                Error?.Invoke(ex);
            }
        }

        private List<double> Decimate(byte[] buffer, int length)
        {
            var output      = new List<double>();
            int sampleCount = length / _bytesPerSample;

            if (_bytesPerSample != 2 || sampleCount <= 0)
                return output;

            double min         = double.MaxValue;
            double max         = double.MinValue;
            int    bucketCount = 0;

            for (int i = 0; i < sampleCount; i++)
            {
                double sample = BitConverter.ToInt16(buffer, i * 2);

                if (sample < min) min = sample;
                if (sample > max) max = sample;
                bucketCount++;

                if (bucketCount >= _samplesPerBucket)
                {
                    output.Add(min);
                    output.Add(max);
                    min         = double.MaxValue;
                    max         = double.MinValue;
                    bucketCount = 0;
                }
            }

            // flush partial bucket at end of block
            if (bucketCount > 0)
            {
                output.Add(min);
                output.Add(max);
            }

            return output;
        }

        public async Task StopAsync()
        {
            try { _cts?.Cancel(); }                          catch { }
            try { await _worker.ConfigureAwait(false); }     catch { }
        }

        public void Dispose()
        {
            StopAsync().GetAwaiter().GetResult();
            _cts?.Dispose();
        }
    }
}
