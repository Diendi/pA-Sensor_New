using System;

namespace pA_Sensor.Model.Communication.SerialParser
{
    /// <summary>
    /// Parses ASCII-based serial data into ushort values and raises events for consumption by measurement components.
    /// Handles synchronization via syncChar, buffering, and memory pooling.
    /// </summary>
    public class AsciiDataParser : DataParserBase
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="AsciiDataParser"/> class, which parses ASCII-encoded data into
        /// measurements.
        /// </summary>
        /// <param name="bitsPerMeasurement">The number of bits used to represent each measurement. Must be a positive value. Defaults to 32.</param>
        public AsciiDataParser (uint bitsPerMeasurement = 32) : base(bitsPerMeasurement) { }

        /// <summary>
        /// Converts ASCII-encoded digit bytes to a 16-bit unsigned integer.
        /// </summary>
        /// <param name="input">The byte span containing the ASCII digits.</param>
        /// <param name="bitOffset">Bit offset in the input span (should be 0 for ASCII, but required by base).</param>
        /// <returns>The converted 16-bit unsigned integer value.</returns>
        internal override ushort ConvertBytesToUShort (ReadOnlySpan<byte> input, int bitOffset = 0)
        {
            // For ASCII, bitOffset should always be 0 and input should be byte-aligned.
            if (bitOffset != 0)
                throw new NotSupportedException("Bit offset is not supported for ASCII digit parsing.");

            ushort value = 0;
            int i = 0;
            // Skip leading spaces
            while (i < input.Length && input[i] == (byte)' ')
                i++;
            for (; i < input.Length; i++)
            {
                if (input[i] < '0' || input[i] > '9')
                    throw new FormatException("Invalid ASCII digit.");
                value = (ushort)(value * 10 + (input[i] - '0'));
            }
            return value;
        }

        /// <summary>
        /// Tries to convert ASCII-encoded digit bytes to a 16-bit unsigned integer.
        /// </summary>
        /// <param name="input">The byte span containing the ASCII digits.</param>
        /// <param name="value">The parsed value if successful, otherwise ushort.MaxValue.</param>
        /// <param name="bitOffset">Bit offset in the input span (should be 0 for ASCII, but required by base).</param>
        /// <returns>True if parsing was successful, false otherwise.</returns>
        internal override bool TryConvertBytesToUShort (ReadOnlySpan<byte> input, out ushort value, int bitOffset = 0)
        {
            // For ASCII, bitOffset should always be 0 and input should be byte-aligned.
            if (bitOffset != 0)
            {
                value = ushort.MaxValue;
                return false;
            }

            value = 0;
            int i = 0;
            // Skip leading spaces
            while (i < input.Length && input[i] == (byte)' ')
                i++;
            for (; i < input.Length; i++)
            {
                if (input[i] < '0' || input[i] > '9')
                {
                    value = ushort.MaxValue;
                    return false;
                }
                value = (ushort)(value * 10 + (input[i] - '0'));
            }
            return true;
        }

        /// <summary>
        /// For ASCII, bits are always byte-aligned and bitIndex must be a multiple of 8.
        /// </summary>
        /// <param name="data">The byte span containing the ASCII data.</param>
        /// <param name="bitIndex">The bit index to start reading from.</param>
        /// <param name="bitsToRead">The number of bits to read.</param>
        /// <param name="value">The parsed value if successful, otherwise ushort.MaxValue.</param>
        /// <returns>True if parsing was successful, false otherwise.</returns>
        internal override bool TryConvertBitsToUShort (ReadOnlySpan<byte> data, int bitIndex, int bitsToRead, out ushort value)
        {
            if (bitIndex % 8 != 0)
            {
                value = ushort.MaxValue;
                return false;
            }
            int byteIndex = bitIndex / 8;
            int byteCount = (bitsToRead + 7) / 8;
            if (byteIndex + byteCount > data.Length)
            {
                value = ushort.MaxValue;
                return false;
            }
            // Use the existing logic for ASCII parsing
            return TryConvertBytesToUShort(data.Slice(byteIndex, byteCount), out value, 0);
        }
    }
}