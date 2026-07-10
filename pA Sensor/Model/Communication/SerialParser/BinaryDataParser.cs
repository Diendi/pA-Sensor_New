using System;

namespace pA_Sensor.Model.Communication.SerialParser
{
    /// <summary>
    /// Parses binary serial data into ushort values and raises events for consumption by measurement components.
    /// Handles synchronization via syncChar, buffering, and memory pooling.
    /// </summary>
    public class BinaryDataParser : DataParserBase
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="BinaryDataParser"/> class, which parses binary data based on
        /// the specified number of bits per measurement.
        /// </summary>
        /// <remarks>This class is designed to handle binary data parsing where measurements are encoded
        /// using a fixed number of bits. The <paramref name="bitsPerMeasurement"/> parameter determines the bit-width
        /// of each measurement, which affects how the binary data is interpreted.</remarks>
        /// <param name="bitsPerMeasurement">The number of bits used to represent each measurement in the binary data. Must be a positive integer. The
        /// default value is 12.</param>
        public BinaryDataParser (uint bitsPerMeasurement = 12) : base(bitsPerMeasurement) { }

        /// <summary>
        /// Converts a span of bytes (possibly not byte-aligned) to a 16-bit unsigned integer.
        /// Handles bitOffset and bitsPerMeasurement as specified in the base class.
        /// Optimized for performance by minimizing branching and using bitwise operations.
        /// </summary>
        /// <param name="input">The byte span containing the binary data.</param>
        /// <param name="bitOffset">Bit offset in the input span.</param>
        /// <returns>The converted 16-bit unsigned integer value.</returns>
        internal override ushort ConvertBytesToUShort (ReadOnlySpan<byte> input, int bitOffset = 0)
        {
            if (bitsPerMeasurement > 16)
                throw new NotSupportedException("Only up to 16 bits per measurement are supported.");

            // Fast path: if bitOffset is 0 and bitsPerMeasurement is 8 or 16 and input is at least 2 bytes
            if (bitOffset == 0)
            {
                if (bitsPerMeasurement == 8 && input.Length >= 1)
                    return input[0];
                if (bitsPerMeasurement == 16 && input.Length >= 2)
                    return (ushort)(input[0] | (input[1] << 8));
            }

            // General case: up to 24 bits (3 bytes) to cover any ushort
            int neededBits = bitsPerMeasurement + bitOffset;
            int neededBytes = (neededBits + 7) / 8;
            if (input.Length < neededBytes)
                throw new ArgumentException("Not enough bytes in input to extract measurement.");

            // Read up to 3 bytes as a little-endian integer
            uint raw = 0;
            for (int i = 0; i < neededBytes; i++)
            {
                raw |= (uint)input[i] << (8 * i);
            }

            raw >>= bitOffset;
            raw &= (uint)((1 << bitsPerMeasurement) - 1);
            return (ushort)raw;
        }

        /// <summary>
        /// Tries to convert a span of bytes (possibly not byte-aligned) to a 16-bit unsigned integer.
        /// Handles bitOffset and bitsPerMeasurement as specified in the base class.
        /// Optimized for performance by minimizing branching and using bitwise operations.
        /// </summary>
        /// <param name="input">The byte span containing the binary data.</param>
        /// <param name="value">The parsed value if successful, otherwise ushort.MaxValue.</param>
        /// <param name="bitOffset">Bit offset in the input span.</param>
        /// <returns>True if parsing was successful, false otherwise.</returns>
        internal override bool TryConvertBytesToUShort (ReadOnlySpan<byte> input, out ushort value, int bitOffset = 0)
        {
            value = 0;
            if (bitsPerMeasurement > 16)
            {
                value = ushort.MaxValue;
                return false;
            }

            int neededBits = bitsPerMeasurement + bitOffset;
            int neededBytes = (neededBits + 7) / 8;
            if (input.Length < neededBytes)
            {
                value = ushort.MaxValue;
                return false;
            }

            uint raw = 0;
            for (int i = 0; i < neededBytes; i++)
            {
                raw |= (uint)input[i] << (8 * i);
            }

            raw >>= bitOffset;
            raw &= (uint)((1 << bitsPerMeasurement) - 1);
            value = (ushort)raw;
            return true;
        }

        /// <summary>
        /// Extracts a ushort value from a bit stream at an arbitrary bit index.
        /// </summary>
        /// <param name="data">The byte span containing the binary data.</param>
        /// <param name="bitIndex">The bit index where the extraction starts.</param>
        /// <param name="bitsToRead">The number of bits to read for the extraction.</param>
        /// <param name="value">The parsed value if successful, otherwise ushort.MaxValue.</param>
        /// <returns>True if parsing was successful, false otherwise.</returns>
        internal override bool TryConvertBitsToUShort (ReadOnlySpan<byte> data, int bitIndex, int bitsToRead, out ushort value)
        {
            value = 0;
            if (bitsToRead > 16 || bitsToRead <= 0)
            {
                value = ushort.MaxValue;
                return false;
            }
            int byteIndex = bitIndex / 8;
            int bitOffset = bitIndex % 8;
            int neededBits = bitsToRead + bitOffset;
            int neededBytes = (neededBits + 7) / 8;
            if (byteIndex + neededBytes > data.Length)
            {
                value = ushort.MaxValue;
                return false;
            }

            uint raw = 0;
            for (int i = 0; i < neededBytes; i++)
            {
                raw = (raw << 8) | data[byteIndex + i];
            }
            int totalBits = neededBytes * 8;
            raw = (raw >> (totalBits - bitsToRead - bitOffset)) & ((1u << bitsToRead) - 1);
            value = (ushort)raw;
            return true;
        }
    }
}