using System;
using System.Collections.Generic;
using System.Text;

namespace pA_Sensor.Model.Communication.SerialParser
{
    /// <summary>
    /// Detects whether the TCP stream uses the legacy '$IIIIUUUU$' ASCII format or
    /// the newer 4-byte binary sample format, then delegates to the matching parser.
    /// </summary>
    public sealed class AutoDetectTcpDataParser : IDataParser
    {
        private const int BinaryProbeLength = 64;
        private const int PasHeaderProbeLength = 8;
        private const int MeasurementSize = 4;
        private const int CurrentValueOffset = 0;
        private const int VoltageValueOffset = 2;

        private readonly AsciiDataParser _asciiParser = new AsciiDataParser();
        private readonly List<byte> _probeBuffer = new List<byte>();
        private readonly List<byte> _pendingMeasurement = new List<byte>();

        private DetectedFormat _format = DetectedFormat.Unknown;
        private bool _binaryHeaderParsed;
        private bool _receiverFrameStreamStarted;
        private int _binaryHeaderLength;
        private long _binaryInputOffset;

        public event EventHandler<MeasurementDataEventArgs> OnDataParsed;
        public event EventHandler<AmountOfMeasurementsChangedEventArgs> OnAmountOfMeasurementsChanged;

        public AutoDetectTcpDataParser ()
        {
            _asciiParser.OnDataParsed += (sender, args) => OnDataParsed?.Invoke(this, args);
            _asciiParser.OnAmountOfMeasurementsChanged += (sender, args) => OnAmountOfMeasurementsChanged?.Invoke(this, args);
        }

        public void ParseBytes (byte[] buffer, Guid sessionGuid)
        {
            if (buffer == null || buffer.Length == 0)
                return;

            if (_format == DetectedFormat.Ascii)
            {
                _asciiParser.ParseBytes(buffer, sessionGuid);
                return;
            }

            if (_format == DetectedFormat.Binary)
            {
                ParseBinaryAsReceiverFrames(buffer, sessionGuid);
                return;
            }

            _probeBuffer.AddRange(buffer);

            if (ContainsSyncChar(_probeBuffer))
            {
                _format = DetectedFormat.Ascii;
                FlushProbeTo(_asciiParser, sessionGuid);
                return;
            }

            if (_probeBuffer.Count >= BinaryProbeLength || (_probeBuffer.Count >= PasHeaderProbeLength && !LooksLikeLegacyAscii(_probeBuffer)))
            {
                _format = DetectedFormat.Binary;
                FlushProbeToBinaryAdapter(sessionGuid);
            }
        }

        public void ClearBuffer (bool resetNumberOfMeasurements = false)
        {
            _probeBuffer.Clear();
            _pendingMeasurement.Clear();
            _format = DetectedFormat.Unknown;
            _binaryHeaderParsed = false;
            _receiverFrameStreamStarted = false;
            _binaryHeaderLength = 0;
            _binaryInputOffset = 0;
            _asciiParser.ClearBuffer(resetNumberOfMeasurements);
        }

        private void FlushProbeTo (IDataParser parser, Guid sessionGuid)
        {
            if (_probeBuffer.Count == 0)
                return;

            byte[] pending = _probeBuffer.ToArray();
            _probeBuffer.Clear();
            parser.ParseBytes(pending, sessionGuid);
        }

        private void FlushProbeToBinaryAdapter (Guid sessionGuid)
        {
            if (_probeBuffer.Count == 0)
                return;

            byte[] pending = _probeBuffer.ToArray();
            _probeBuffer.Clear();
            ParseBinaryAsReceiverFrames(pending, sessionGuid);
        }

        private void ParseBinaryAsReceiverFrames (byte[] bytes, Guid sessionGuid)
        {
            byte[] formattedFrames = FormatBinaryLikeReceiver(bytes);
            if (formattedFrames.Length > 0)
                _asciiParser.ParseBytes(formattedFrames, sessionGuid);
        }

        private byte[] FormatBinaryLikeReceiver (byte[] bytes)
        {
            var formatted = new StringBuilder();
            int index = 0;

            if (!_binaryHeaderParsed)
            {
                if (bytes.Length < PasHeaderProbeLength)
                {
                    _pendingMeasurement.AddRange(bytes);
                    return Array.Empty<byte>();
                }

                _binaryHeaderParsed = true;
                _binaryHeaderLength = HasPasHeader(bytes)
                    ? BitConverter.ToInt32(bytes, 4)
                    : 0;
            }

            if (_binaryInputOffset < _binaryHeaderLength)
            {
                int skip = (int)Math.Min(_binaryHeaderLength - _binaryInputOffset, bytes.Length);
                _binaryInputOffset += skip;
                index += skip;
            }

            if (_pendingMeasurement.Count > 0)
            {
                int missing = MeasurementSize - _pendingMeasurement.Count;
                int take = Math.Min(missing, bytes.Length - index);

                for (int i = 0; i < take; i++)
                    _pendingMeasurement.Add(bytes[index + i]);

                index += take;

                if (_pendingMeasurement.Count == MeasurementSize)
                {
                    AppendReceiverFrame(formatted, _pendingMeasurement.ToArray(), 0);
                    _pendingMeasurement.Clear();
                }
            }

            while (index + MeasurementSize <= bytes.Length)
            {
                AppendReceiverFrame(formatted, bytes, index);
                index += MeasurementSize;
            }

            for (; index < bytes.Length; index++)
                _pendingMeasurement.Add(bytes[index]);

            return formatted.Length == 0
                ? Array.Empty<byte>()
                : Encoding.ASCII.GetBytes(formatted.ToString());
        }

        private void AppendReceiverFrame (StringBuilder formatted, byte[] bytes, int offset)
        {
            ushort current = NormalizeAdcValue(ReadUInt16LittleEndian(bytes, offset + CurrentValueOffset));
            ushort voltage = NormalizeAdcValue(ReadUInt16LittleEndian(bytes, offset + VoltageValueOffset));

            if (!_receiverFrameStreamStarted)
            {
                formatted.Append('$');
                _receiverFrameStreamStarted = true;
            }

            formatted.Append(current.ToString("D4"));
            formatted.Append(voltage.ToString("D4"));
            formatted.Append('$');
        }

        private static bool ContainsSyncChar (List<byte> bytes)
        {
            for (int i = 0; i < bytes.Count; i++)
            {
                if (bytes[i] == (byte)'$')
                    return true;
            }

            return false;
        }

        private static bool LooksLikeLegacyAscii (List<byte> bytes)
        {
            for (int i = 0; i < bytes.Count; i++)
            {
                byte value = bytes[i];
                if (value == (byte)' ' || value == (byte)'$' || (value >= (byte)'0' && value <= (byte)'9'))
                    continue;

                return false;
            }

            return true;
        }

        private static bool HasPasHeader (byte[] bytes)
        {
            return bytes.Length >= PasHeaderProbeLength
                && bytes[0] == (byte)'P'
                && bytes[1] == (byte)'A'
                && bytes[2] == (byte)'S'
                && bytes[3] == (byte)'1';
        }

        private static ushort ReadUInt16LittleEndian (byte[] bytes, int offset)
        {
            return (ushort)(bytes[offset] | (bytes[offset + 1] << 8));
        }

        private static ushort NormalizeAdcValue (ushort value)
        {
            return (ushort)(value & 0x0FFF);
        }

        private enum DetectedFormat
        {
            Unknown,
            Ascii,
            Binary
        }
    }
}
