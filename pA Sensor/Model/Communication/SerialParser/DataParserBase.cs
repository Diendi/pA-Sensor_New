using System;
using System.Buffers;
using System.Buffers.Text;
using System.Collections.Generic;

namespace pA_Sensor.Model.Communication.SerialParser
{
    public abstract class DataParserBase : IDataParser
    {
        /// <summary>
        /// Expected bit count per measurement.
        /// </summary>
        internal readonly int bitsPerMeasurement;

        /// <summary>
        /// Number of bytes per command, used for parsing and validation.
        /// </summary>
        internal readonly int bytesPerStatus = 5; //alt 4

        // Possible statusmessages: 5 Bytes total
        // {'f'}{ID}{frequency}{1}{2}{3} (5 bytes total)
        // {'g'}{ID}{gain}{1}{2}{3} (5 bytes total)
        // Possible statusmessages: 4 Bytes total (ID omitted, for single sensor/receiver pair)
        // {'f'}{frequency}{1}{2}{3} (4 bytes total)
        // {'g'}{gain}{1}{2}{3} (4 bytes total)


        /// <summary>
        /// Buffer for unparsed data left over from the previous call.
        /// </summary>
        internal readonly List<byte> leftoverBuffer;

        /// <summary>
        /// Previously detected number of measurements (used to detect configuration changes).
        /// </summary>
        internal int previousNumberOfMeasurements = -1;

        /// <summary>
        /// Number of samples to check for a change in the number of measurements.
        /// </summary>
        internal const int recheckSampleCount = 4;

        /// <summary>
        /// Character used for synchronization. The parser looks for this character to identify the start of a new packet.
        /// </summary>
        internal char syncChar;

        internal Guid previousSessionGuid = Guid.Empty;

        public event EventHandler<AmountOfMeasurementsChangedEventArgs> OnAmountOfMeasurementsChanged;
        public event EventHandler<MeasurementDataEventArgs> OnDataParsed;

        /// <summary>
        /// Initializes a new instance of the DataParserBase class.
        /// </summary>
        /// <param name="bitsPerMeasurement">How many bits each measurement takes.</param>
        /// <param name="syncChar">The sync char to sync the measurements to the corresponding bits.</param>
        public DataParserBase (uint bitsPerMeasurement, char syncChar = '$')
        {
            if (bitsPerMeasurement == bytesPerStatus * 8)
                throw new ArgumentException("bitsPerMeasurement cannot be equal to bytesPerStatus * 8. (Data and Status have to be discernible)", nameof(bitsPerMeasurement));
            this.bitsPerMeasurement = (int)bitsPerMeasurement;
            this.syncChar = syncChar;
            int bytesPerMeasurement = (this.bitsPerMeasurement + 7) / 8;
            leftoverBuffer = new List<byte>(bytesPerMeasurement);
        }

        /// <summary>
        /// Converts a byte array to a 16-bit unsigned integer.
        /// </summary>
        /// <param name="input">The byte array to convert. The array must contain enough bytes to cover bitsPerMeasurement.</param>
        /// <param name="bitOffset">Bit offset in the input span.</param>
        /// <returns>The converted 16-bit unsigned integer value.</returns>
        internal abstract ushort ConvertBytesToUShort (ReadOnlySpan<byte> input, int bitOffset = 0);

        /// <summary>
        /// Tries to convert a byte array to a 16-bit unsigned integer.
        /// </summary>
        /// <param name="input">The byte array to convert.</param>
        /// <param name="value">The parsed value if successful, otherwise 0.</param>
        /// <param name="bitOffset">Bit offset in the input span.</param>
        /// <returns>True if parsing was successful, false otherwise.</returns>
        internal abstract bool TryConvertBytesToUShort (ReadOnlySpan<byte> input, out ushort value, int bitOffset = 0);

        /// <summary>
        /// Tries to extract a ushort value from a bit stream.
        /// </summary>
        /// <param name="data">The byte span containing the bit stream.</param>
        /// <param name="bitIndex">The starting bit index in the stream.</param>
        /// <param name="bitsToRead">The number of bits to read for the value.</param>
        /// <param name="value">The parsed value if successful, otherwise ushort.MaxValue.</param>
        /// <returns>True if parsing was successful, false otherwise.</returns>
        internal abstract bool TryConvertBitsToUShort (ReadOnlySpan<byte> data, int bitIndex, int bitsToRead, out ushort value);

        /// <summary>
        /// Clears buffered sync state and measurement count, resetting the parser.
        /// </summary>
        public void ClearBuffer (bool resetNumberOfMeasurements = false)
        {
            leftoverBuffer.Clear();
            if (resetNumberOfMeasurements)
                previousNumberOfMeasurements = -1;
        }

        /// <summary>
        /// Parses a buffer of ASCII-encoded measurement data. Synchronizes on syncChar and buffers partial messages.
        /// </summary>
        /// <param name="buffer">Newly received serial data.</param>
        public void ParseBytes (byte[] buffer, Guid sessionGuid)
        {
            Status? status = null;
            int? statusValue = null;
            int? sensorId = null;

            // Commented out to avoid clearing the buffer on sync command
            //if (previousSessionGuid != sessionGuid)
            //{
            //    ClearBuffer();
            //    previousSessionGuid = sessionGuid;
            //}

            if (buffer == null || buffer.Length == 0)
                throw new ArgumentException("Buffer cannot be null or empty.", nameof(buffer));

            // Efficient buffer combination using Array.Copy
            int totalLength = leftoverBuffer.Count + buffer.Length;
            byte[] combinedBuffer = new byte[totalLength];
            if (leftoverBuffer.Count > 0)
                leftoverBuffer.CopyTo(combinedBuffer, 0);
            if (buffer.Length > 0)
                Array.Copy(buffer, 0, combinedBuffer, leftoverBuffer.Count, buffer.Length);
            leftoverBuffer.Clear();

            int bufferIndex = 0;
            bool syncAchieved = false;
            int sampleCounter = 0;

            int bytesPerMeasurement = (bitsPerMeasurement + 7) / 8;
            int bytesPerPacket = (bitsPerMeasurement * previousNumberOfMeasurements) / 8;

            // Allocate pooled buffers per channel
            List<ushort[]> parsedBuffers = new List<ushort[]>();
            if (previousNumberOfMeasurements > 0)
            {
                // Calculate estimatedSamples using bits, then round up to the next integer
                int estimatedSamples = (int)Math.Ceiling(
                    (double)(combinedBuffer.Length * 8) / (previousNumberOfMeasurements * bitsPerMeasurement)
                );
                for (int i = 0; i < previousNumberOfMeasurements; i++)
                {
                    var array = ArrayPool<ushort>.Shared.Rent(estimatedSamples > 0 ? estimatedSamples : 1);
                    parsedBuffers.Add(array);
                }
            }

            try
            {
                while (bufferIndex < combinedBuffer.Length)
                {
                    if (!syncAchieved)
                    {
                        // Search for the beginning of the frame
                        if (combinedBuffer[bufferIndex] == syncChar)
                        {
                            syncAchieved = true;
                            bufferIndex++;
                        }
                        else
                        {
                            bufferIndex++;
                        }
                    }
                    else
                    {
                        // Start of frame located
                        int startIndex = bufferIndex;

                        // Search for the end of the frame
                        while (bufferIndex < combinedBuffer.Length && combinedBuffer[bufferIndex] != syncChar)
                            bufferIndex++;

                        // Frame is complete
                        if (bufferIndex < combinedBuffer.Length && combinedBuffer[bufferIndex] == syncChar)
                        {
                            int frameLength = bufferIndex - startIndex;
                            int frameBits = frameLength * 8;

                            // Only check for measurement count change if the packet width changed
                            if (frameLength != bytesPerPacket)
                            {
                                var tempVar = new ReadOnlySpan<byte>(combinedBuffer, startIndex, frameLength);
                                // If the new width is the status length, handle as status packet
                                if (frameLength == bytesPerStatus)
                                {
                                    if (ParseStatus(new ReadOnlySpan<byte>(combinedBuffer, startIndex, bytesPerStatus),
                                            out sensorId, out status, out statusValue))
                                    {
                                        BufferRemainingBytes(combinedBuffer.AsSpan(startIndex + bytesPerStatus, combinedBuffer.Length - startIndex - bytesPerStatus));

                                        return; // Exit after processing status packet
                                    }
                                }

                                // Calculate new number of measurements and check for partials
                                double exactNumberOfMeasurements = (double)frameBits / bitsPerMeasurement;
                                int numberOfMeasurements = (int)exactNumberOfMeasurements;
                                bool hasPartialMeasurement = (exactNumberOfMeasurements - numberOfMeasurements) > 0.0;

                                // Recheck logic for measurement count change
                                if (!hasPartialMeasurement && RecheckMeasurementCountChange(combinedBuffer, ref bufferIndex, frameLength, numberOfMeasurements))
                                {
                                    BufferRemainingBytes(combinedBuffer.AsSpan(startIndex, combinedBuffer.Length - startIndex));
                                    OnAmountOfMeasurementsChanged?.Invoke(
                                        this,
                                        new AmountOfMeasurementsChangedEventArgs(previousNumberOfMeasurements, numberOfMeasurements)
                                    );
                                    previousNumberOfMeasurements = numberOfMeasurements;
                                    return;
                                }
                                else
                                {
                                    // Skip inconsistent packet and continue parsing
                                    bufferIndex++; // Ensure bufferIndex is incremented to avoid reprocessing the same data
                                    continue;
                                }
                            }

                            // Normal, valid packet (width unchanged)
                            int numberOfMeasurementsNormal = previousNumberOfMeasurements;
                            if (numberOfMeasurementsNormal > 0 && frameLength == bytesPerPacket)
                            {
                                sampleCounter = ParsePacket(
                                    new ReadOnlySpan<byte>(combinedBuffer, startIndex, numberOfMeasurementsNormal * bytesPerMeasurement),
                                    parsedBuffers,
                                    numberOfMeasurementsNormal,
                                    sampleCounter
                                );
                            }
                            // --- Output ushort.MaxValue if frameLength is less than bitsPerMeasurement longer or shorter than expected ---
                            // This logic is NOT applied during recheck, only for normal parsing
                            else if (

                                    previousNumberOfMeasurements > 0 &&
                                    (
                                        frameLength * 8 < (previousNumberOfMeasurements + 1) * bitsPerMeasurement ||
                                        frameLength * 8 > (previousNumberOfMeasurements - 1) * bitsPerMeasurement
                                    )
                                )
                            {
                                // Output a sample with all channels set to ushort.MaxValue
                                for (int i = 0; i < previousNumberOfMeasurements; i++)
                                {
                                    parsedBuffers[i][sampleCounter] = ushort.MaxValue;
                                }
                                sampleCounter++;
                            }
                        }
                        else
                        {
                            // Incomplete frame – store and return
                            BufferRemainingBytes(combinedBuffer.AsSpan(startIndex, combinedBuffer.Length - startIndex));
                            return;
                        }

                        syncAchieved = false;
                    }
                }

                // Finalize parsed packet
                //FireDataParsed(parsedBuffers, sampleCounter);
            }
            catch (Exception ex)
            {
                // Handle parsing errors (e.g., invalid data format)
                Console.WriteLine($"Error parsing data: {ex.Message}");
            }
            finally
            {
                // Always return rented buffers
                foreach (var parsedDataBuffer in parsedBuffers)
                {
                    ArrayPool<ushort>.Shared.Return(parsedDataBuffer);
                }
                // Finalize parsed packet
                FireDataParsed(parsedBuffers, sampleCounter, sessionGuid, sensorId, status, statusValue);
            }
        }

        /// <summary>
        /// Helper for rechecking measurement count change to avoid false positives due to transmission errors.
        /// This method does NOT output any samples or fire data events.
        /// </summary>
        /// <param name="buffer">The combined buffer.</param>
        /// <param name="bufferIndex">Reference to the current buffer index (will be advanced).</param>
        /// <param name="frameLength">The length of the current frame.</param>
        /// <param name="numberOfMeasurements">The detected number of measurements in the current frame.</param>
        /// <returns>True if the change is consistent, false if likely a transmission error.</returns>
        private bool RecheckMeasurementCountChange (byte[] buffer, ref int bufferIndex, int frameLength, int numberOfMeasurements)
        {
            bool isConsistent = true;
            int localBufferIndex = bufferIndex;

            for (int i = 0; i < recheckSampleCount; i++)
            {
                int nextStartIndex = localBufferIndex + 1;
                int nextEndIndex = nextStartIndex;

                // Find the next sync character
                while (nextEndIndex < buffer.Length && buffer[nextEndIndex] != syncChar)
                    nextEndIndex++;

                if (nextEndIndex >= buffer.Length)
                {
                    isConsistent = false;
                    bufferIndex = buffer.Length; // Move to the end of the buffer to exit gracefully
                    break;
                }

                int nextFrameLength = nextEndIndex - nextStartIndex;
                int nextNumberOfMeasurements = nextFrameLength * 8 / bitsPerMeasurement;
                if (nextNumberOfMeasurements != numberOfMeasurements)
                {
                    isConsistent = false;
                    bufferIndex = nextEndIndex; // Skip inconsistent packet
                    break;
                }

                localBufferIndex = nextEndIndex; // Move to the next packet
            }

            if (isConsistent)
            {
                // Only update bufferIndex if all checks passed
                // (the main loop will handle the rest)
            }

            return isConsistent;
        }

        /// <summary>
        /// Stores unsynchronized trailing bytes for reuse in next ParseBytes call.
        /// </summary>
        /// <param name="remaining">Bytes after the last complete sync block.</param>
        internal void BufferRemainingBytes (ReadOnlySpan<byte> remaining)
        {
            if (remaining.Length == 0)
                return;
            if (remaining[0] != (byte)syncChar)
                leftoverBuffer.Add((byte)syncChar);
            for (int i = 0; i < remaining.Length; i++)
                leftoverBuffer.Add(remaining[i]);
        }

        /// <summary>
        /// Converts the parsed data into ReadOnlyMemory slices and fires the OnDataParsed event.
        /// </summary>
        internal void FireDataParsed (List<ushort[]> parsedBuffers, int sampleCounter, Guid sessionGuid, int? sensorId = null, Status? status = null, int? statusValue = null)
        {
            if (parsedBuffers.Count == 0 || sampleCounter == 0)
                return;

            var output = new ReadOnlyMemory<ushort>[parsedBuffers.Count];
            for (int i = 0; i < parsedBuffers.Count; i++)
            {
                output[i] = new ReadOnlyMemory<ushort>(parsedBuffers[i], 0, sampleCounter);
            }

            if (sensorId == null && bytesPerStatus == 5) // Either sensor ID is provided or status packet is 4 bytes
            {
                status = null; // No status packet, so no status
                statusValue = null; // No status value
            }
            if (status == Status.Sync)
                ClearBuffer();

            var args = new MeasurementDataEventArgs(output, previousNumberOfMeasurements, sessionGuid, sensorId, new StatusDataEventArgs(status, statusValue));
            OnDataParsed?.Invoke(this, args);
        }

        /// <summary>
        /// Parses a single synchronized packet and stores parsed values into the channel buffers.
        /// </summary>
        /// <param name="packet">Span containing a full packet between sync characters.</param>
        /// <param name="parsedData">List of per-channel buffers.</param>
        /// <param name="numberOfMeasurements">Channel count (number of sensors).</param>
        /// <param name="sampleCounter">Current sample index.</param>
        /// <returns>Updated sampleCounter.</returns>
        internal int ParsePacket (ReadOnlySpan<byte> packet, List<ushort[]> parsedData, int numberOfMeasurements, int sampleCounter)
        {
            for (int i = 0; i < numberOfMeasurements; i++)
            {
                int bitStart = i * bitsPerMeasurement;
                int byteStart = bitStart / 8;
                int bitOffset = bitStart % 8;
                int bitsNeeded = bitsPerMeasurement;
                int bytesNeeded = (bitOffset + bitsNeeded + 7) / 8; // Minimum bytes to cover the bits

                if (byteStart + bytesNeeded > packet.Length)
                    throw new InvalidOperationException("Packet does not contain enough data for all measurements.");

                ushort value;
                if (!TryConvertBitsToUShort(packet.Slice(byteStart, bytesNeeded), bitOffset, bitsPerMeasurement, out value))
                {
                    Console.WriteLine($"Failed to parse measurement data at measurement {i}.");
                }
                parsedData[i][sampleCounter] = value;
            }

            return sampleCounter + 1;
        }

        /// <summary>
        /// Parses a status packet and handles the status data.
        /// </summary>
        /// <param name="statusPacket">Span containing the status packet.</param>
        /// <param name="sessionGuid">The session GUID.</param>
        internal virtual bool ParseStatus (ReadOnlySpan<byte> statusPacket, out int? sensorId, out Status? status, out int? statusValue)
        {
            var success = true;
            status = Status.None;
            statusValue = null;

            sensorId = null;
            if (statusPacket.Length != bytesPerStatus)
                throw new ArgumentException($"Status packet must be {bytesPerStatus} bytes long.", nameof(statusPacket));

            //check the first byte of the status packet
            switch ((char)statusPacket[0])
            {
                case 'f': // Frequency packet
                    status = Status.Frequency;
                    uint raw = 0;
                    int offset = bytesPerStatus - 3; // Start index of the 3-byte frequency
                    for (int i = 0; i < 3; ++i)
                    {
                        raw |= (uint)statusPacket[offset + i] << (8 * (2 - i));
                    }
                    statusValue = (int)(raw & 0xFFFFFFFF);
                    break;
                case 'g': // Gain packet
                    status = Status.Gain;
                    int maxGainLength = 3; // Maximum length for gain value
                    int offsetGain = bytesPerStatus - maxGainLength; // Start index of the 3-byte gain

                    // Slice für die 3 Ziffern
                    ReadOnlySpan<byte> gainSpan = statusPacket.Slice(offsetGain, maxGainLength);

                    if (!Utf8Parser.TryParse(gainSpan, out int gain, out int bytesConsumed))
                        throw new FormatException("Failed to parse gain value from status packet.");
                    statusValue = gain;
                    break;
                case 's':
                    if (statusPacket[1] == 'y' &&
                        statusPacket[2] == 'n' &&
                        statusPacket[3] == 'c')
                    {
                        status = Status.Sync;
                        statusValue = null; // Sync packets do not carry a value
                    }
                    break;
                default:
                    success = false;
                    break;
            }

            if (bytesPerStatus == 5)
            {
                // Extract sensor ID from the second byte
                if (statusPacket.Length > 1 && statusPacket[1] >= 0 && statusPacket[1] <= 255)
                {
                    sensorId = statusPacket[1]; // Assuming sensor ID is a byte value
                }
                else
                {
                    sensorId = null; // Invalid sensor ID, set to null
                    success = false;
                }
            }

            return success;
        }
    }
}