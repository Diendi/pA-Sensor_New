using System;

namespace pA_Sensor.Model.Communication.Streaming
{
    /// <summary>
    /// Immutable data transfer object representing one received network block.
    /// The buffer is a private copy — safe to pass across thread boundaries.
    /// </summary>
    public sealed class RawDataBlock
    {
        public RawDataBlock(byte[] buffer, int length, DateTime timestampUtc)
        {
            Buffer      = buffer ?? throw new ArgumentNullException(nameof(buffer));
            Length      = length;
            TimestampUtc = timestampUtc;
        }

        /// <summary>Private copy of the received bytes.</summary>
        public byte[]   Buffer       { get; }

        /// <summary>Number of valid bytes in Buffer.</summary>
        public int      Length       { get; }

        /// <summary>UTC timestamp at the moment of reception.</summary>
        public DateTime TimestampUtc { get; }
    }
}
