using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace pA_Sensor.Model.Communication.SerialParser
{
    /// <summary>
    /// Parses the TCP measurement stream used by the Ethernet firmware.
    /// Preferred format is PAS2:
    /// magic "PAS2", uint16 headerLength, uint16 version, uint64 sampleCounterStart,
    /// uint32 sampleRateHz, uint32 sampleCount, then current/voltage uint16 pairs.
    /// Header integer fields are little-endian. Payload values remain big-endian.
    /// </summary>
    public sealed class TcpMeasurementDataParser : IDataParser
    {
        private const int NumberOfMeasurements = 2;
        private const int MeasurementSize = 4;
        private const int Pas2HeaderLength = 24;
        private const int MaxFrameSamples = 2_000_000;
        private const int MaxDiagnosticFrames = 64;

        private readonly List<byte> _streamBuffer = new List<byte>();
        private bool _measurementCountPublished;
        private int _pas2DiagnosticFrameCount;

        public event EventHandler<MeasurementDataEventArgs> OnDataParsed;
        public event EventHandler<AmountOfMeasurementsChangedEventArgs> OnAmountOfMeasurementsChanged;

        public void ParseBytes (byte[] buffer, Guid sessionGuid)
        {
            if (buffer == null || buffer.Length == 0)
                return;

            _streamBuffer.AddRange(buffer);
            ParseAvailableFrames(sessionGuid);
        }

        public void ClearBuffer (bool resetNumberOfMeasurements = false)
        {
            _streamBuffer.Clear();
            if (resetNumberOfMeasurements)
                _measurementCountPublished = false;
        }

        private void ParseAvailableFrames (Guid sessionGuid)
        {
            while (_streamBuffer.Count >= MeasurementSize)
            {
                int pas2Index = IndexOfMarker(_streamBuffer, (byte)'P', (byte)'A', (byte)'S', (byte)'2');
                if (pas2Index < 0)
                {
                    ParseLegacyRawSamples(sessionGuid);
                    return;
                }

                if (pas2Index > 0)
                {
                    int legacyBytes = (pas2Index / MeasurementSize) * MeasurementSize;
                    if (legacyBytes > 0)
                        ParseLegacyRawSamples(sessionGuid, legacyBytes);

                    int remainderBytes = pas2Index - legacyBytes;
                    if (remainderBytes > 0 && _streamBuffer.Count >= remainderBytes)
                        _streamBuffer.RemoveRange(0, remainderBytes);

                    continue;
                }

                if (_streamBuffer.Count < Pas2HeaderLength)
                    return;

                int headerLength = ReadUInt16LittleEndian(_streamBuffer, 4);
                int version = ReadUInt16LittleEndian(_streamBuffer, 6);
                ulong sampleCounterStart = ReadUInt64LittleEndian(_streamBuffer, 8);
                uint sampleRateHz = ReadUInt32LittleEndian(_streamBuffer, 16);
                uint sampleCount = ReadUInt32LittleEndian(_streamBuffer, 20);

                if (headerLength < Pas2HeaderLength || version != 2 || sampleCount > MaxFrameSamples)
                {
                    _streamBuffer.RemoveAt(0);
                    continue;
                }

                long frameLength = (long)headerLength + (long)sampleCount * MeasurementSize;
                if (frameLength > int.MaxValue)
                {
                    _streamBuffer.RemoveAt(0);
                    continue;
                }

                if (_streamBuffer.Count < frameLength)
                    return;

                ParsePas2Payload((int)headerLength, (int)sampleCount, sampleCounterStart, sampleRateHz, sessionGuid);
                _streamBuffer.RemoveRange(0, (int)frameLength);
            }
        }

        private void ParsePas2Payload (int payloadOffset, int sampleCount, ulong sampleCounterStart, uint sampleRateHz, Guid sessionGuid)
        {
            if (sampleCount <= 0)
                return;

            PublishMeasurementCount();

            ushort[] currentValues = new ushort[sampleCount];
            ushort[] voltageValues = new ushort[sampleCount];
            int zeroPairCount = 0;
            int firstZeroPairIndex = -1;
            bool insideZeroRun = false;
            int zeroRunStart = -1;
            List<string> zeroRuns = _pas2DiagnosticFrameCount < MaxDiagnosticFrames
                ? new List<string>()
                : null;
            List<string> boundarySamples = _pas2DiagnosticFrameCount < MaxDiagnosticFrames
                ? new List<string>()
                : null;

            for (int i = 0; i < sampleCount; i++)
            {
                int offset = payloadOffset + i * MeasurementSize;
                ushort rawCurrent = ReadUInt16BigEndian(_streamBuffer, offset);
                ushort rawVoltage = ReadUInt16BigEndian(_streamBuffer, offset + 2);
                ushort current = NormalizeAdcValue(rawCurrent);
                ushort voltage = NormalizeAdcValue(rawVoltage);

                currentValues[i] = current;
                voltageValues[i] = voltage;

                if (current == 0 && voltage == 0)
                {
                    zeroPairCount++;
                    if (firstZeroPairIndex < 0)
                        firstZeroPairIndex = i;

                    if (!insideZeroRun)
                    {
                        insideZeroRun = true;
                        zeroRunStart = i;
                    }
                }
                else if (insideZeroRun)
                {
                    AddZeroRun(zeroRuns, zeroRunStart, i - zeroRunStart);
                    insideZeroRun = false;
                }

                if (boundarySamples != null && (i < 4 || i >= sampleCount - 4))
                {
                    boundarySamples.Add(string.Format(
                        "{0}:0x{1:X4}/0x{2:X4}->0x{3:X3}/0x{4:X3}",
                        i,
                        rawCurrent,
                        rawVoltage,
                        current,
                        voltage));
                }
            }

            if (insideZeroRun)
                AddZeroRun(zeroRuns, zeroRunStart, sampleCount - zeroRunStart);

            WritePas2FrameDiagnostics(sampleCounterStart, sampleRateHz, sampleCount, zeroPairCount, firstZeroPairIndex, zeroRuns, boundarySamples);

            var measurements = new ReadOnlyMemory<ushort>[]
            {
                currentValues,
                voltageValues
            };

            OnDataParsed?.Invoke(
                this,
                new MeasurementDataEventArgs(
                    measurements,
                    NumberOfMeasurements,
                    sessionGuid,
                    null,
                    new StatusDataEventArgs(Status.None, null),
                    sampleCounterStart,
                    sampleRateHz));
        }

        private void WritePas2FrameDiagnostics (
            ulong sampleCounterStart,
            uint sampleRateHz,
            int sampleCount,
            int zeroPairCount,
            int firstZeroPairIndex,
            List<string> zeroRuns,
            List<string> boundarySamples)
        {
            if (boundarySamples == null || _pas2DiagnosticFrameCount >= MaxDiagnosticFrames)
                return;

            string path = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "pas2-frame-diagnostics.csv");
            bool writeHeader = _pas2DiagnosticFrameCount == 0;

            try
            {
                using (var writer = new StreamWriter(path, !writeHeader, Encoding.ASCII))
                {
                    if (writeHeader)
                    {
                        writer.WriteLine("timestamp,frame,sampleCounterStart,sampleRateHz,sampleCount,zeroPairCount,firstZeroPairIndex,zeroRuns,boundarySamples");
                    }

                    writer.WriteLine(string.Join(
                        ",",
                        EscapeCsv(DateTime.Now.ToString("O")),
                        _pas2DiagnosticFrameCount.ToString(),
                        sampleCounterStart.ToString(),
                        sampleRateHz.ToString(),
                        sampleCount.ToString(),
                        zeroPairCount.ToString(),
                        firstZeroPairIndex.ToString(),
                        EscapeCsv(zeroRuns == null ? string.Empty : string.Join("; ", zeroRuns)),
                        EscapeCsv(string.Join("; ", boundarySamples))));
                }

                _pas2DiagnosticFrameCount++;
            }
            catch (IOException)
            {
                // Diagnostics must never interrupt live measurement parsing.
            }
            catch (UnauthorizedAccessException)
            {
                // Diagnostics must never interrupt live measurement parsing.
            }
        }

        private static string EscapeCsv (string value)
        {
            if (value == null)
                return string.Empty;

            return "\"" + value.Replace("\"", "\"\"") + "\"";
        }

        private static void AddZeroRun (List<string> zeroRuns, int startIndex, int length)
        {
            if (zeroRuns == null || length <= 0)
                return;

            if (zeroRuns.Count < 24)
            {
                zeroRuns.Add(string.Format("{0}:{1}", startIndex, length));
            }
            else if (zeroRuns.Count == 24)
            {
                zeroRuns.Add("...");
            }
        }

        private void ParseLegacyRawSamples (Guid sessionGuid, int byteLimit = -1)
        {
            int availableBytes = byteLimit >= 0 ? byteLimit : Math.Max(0, _streamBuffer.Count - 3);
            int sampleCount = availableBytes / MeasurementSize;
            if (sampleCount <= 0)
                return;

            PublishMeasurementCount();

            ushort[] currentValues = new ushort[sampleCount];
            ushort[] voltageValues = new ushort[sampleCount];

            for (int i = 0; i < sampleCount; i++)
            {
                int offset = i * MeasurementSize;
                currentValues[i] = NormalizeAdcValue(ReadUInt16BigEndian(_streamBuffer, offset));
                voltageValues[i] = NormalizeAdcValue(ReadUInt16BigEndian(_streamBuffer, offset + 2));
            }

            _streamBuffer.RemoveRange(0, sampleCount * MeasurementSize);

            var measurements = new ReadOnlyMemory<ushort>[]
            {
                currentValues,
                voltageValues
            };

            OnDataParsed?.Invoke(
                this,
                new MeasurementDataEventArgs(
                    measurements,
                    NumberOfMeasurements,
                    sessionGuid,
                    null,
                    new StatusDataEventArgs(Status.None, null)));
        }

        private void PublishMeasurementCount ()
        {
            if (_measurementCountPublished)
                return;

            _measurementCountPublished = true;
            OnAmountOfMeasurementsChanged?.Invoke(
                this,
                new AmountOfMeasurementsChangedEventArgs(-1, NumberOfMeasurements));
        }

        private static int IndexOfMarker (List<byte> bytes, byte b0, byte b1, byte b2, byte b3)
        {
            for (int i = 0; i <= bytes.Count - 4; i++)
            {
                if (bytes[i] == b0
                    && bytes[i + 1] == b1
                    && bytes[i + 2] == b2
                    && bytes[i + 3] == b3)
                {
                    return i;
                }
            }

            return -1;
        }

        private static ushort NormalizeAdcValue (ushort value)
        {
            return (ushort)(value & 0x0FFF);
        }

        private static ushort ReadUInt16LittleEndian (List<byte> bytes, int offset)
        {
            return (ushort)(bytes[offset] | (bytes[offset + 1] << 8));
        }

        private static uint ReadUInt32LittleEndian (List<byte> bytes, int offset)
        {
            return (uint)(bytes[offset]
                | (bytes[offset + 1] << 8)
                | (bytes[offset + 2] << 16)
                | (bytes[offset + 3] << 24));
        }

        private static ulong ReadUInt64LittleEndian (List<byte> bytes, int offset)
        {
            uint low = ReadUInt32LittleEndian(bytes, offset);
            uint high = ReadUInt32LittleEndian(bytes, offset + 4);
            return low | ((ulong)high << 32);
        }

        private static ushort ReadUInt16BigEndian (List<byte> bytes, int offset)
        {
            return (ushort)((bytes[offset] << 8) | bytes[offset + 1]);
        }
    }
}
