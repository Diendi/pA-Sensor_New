using System;
using System.Runtime.InteropServices;
using System.Text;

namespace pA_Sensor.Model.PowerSupply
{
    /// <summary>
    /// Real implementation of MatsusadaPowerSupply using hardware access.
    /// </summary>
    public class MatsusadaPowerSupply : MatsusadaPowerSupplyBase
    {
        #region Define DLL Import
        [DllImport("ftd2xx.dll")]
        public static extern UInt32 FT_Open (Int16 DeviceNumber, ref IntPtr ftHandle);
        [DllImport("ftd2xx.dll")]
        public static extern UInt32 FT_OpenEx (string ftArg1, UInt32 ftFlags, ref IntPtr ftHandle);
        [DllImport("ftd2xx.dll")]
        public static extern UInt32 FT_SetBaudRate (IntPtr ftHandle, UInt32 BaudRate);
        [DllImport("ftd2xx.dll")]
        public static extern UInt32 FT_SetDataCharacteristics (IntPtr ftHandle, uint WordLength, uint StopBits, uint Parity);
        [DllImport("ftd2xx.dll")]
        public static extern UInt32 FT_SetFlowControl (IntPtr ftHandle, uint FlowControl, uint XonChar, uint XoffChar);
        [DllImport("ftd2xx.dll")]
        public static extern UInt32 FT_SetTimeouts (IntPtr ftHandle, UInt32 ReadTimeout, UInt32 WriteTimeout);
        [DllImport("ftd2xx.dll")]
        public static extern UInt32 FT_Purge (IntPtr ftHandle, UInt32 Mask);
        [DllImport("ftd2xx.dll")]
        public static extern UInt32 FT_Close (IntPtr ftHandle);
        [DllImport("ftd2xx.dll")]
        public static extern UInt32 FT_Write (IntPtr ftHandle, string Buffer, UInt32 BufferSize, ref UInt32 BytesWritten);
        [DllImport("ftd2xx.dll")]
        public static extern UInt32 FT_Read (IntPtr ftHandle, StringBuilder Buffer, UInt32 BufferSize, ref UInt32 BytesReturned);
        [DllImport("ftd2xx.dll")]
        public static extern UInt32 FT_ResetDevice (IntPtr ftHandle);
        [DllImport("ftd2xx.dll")]
        public static extern UInt32 FT_GetQueueStatus (IntPtr ftHandle, ref UInt32 RxBytes);
        [DllImport("ftd2xx.dll")]
        public static extern UInt32 FT_GetStatus (IntPtr ftHandle, ref UInt32 RxBytes, ref UInt32 TxBytes, ref UInt32 Bytes);
        #endregion

        #region Member Constants
        public const UInt32 FT_OK = 0;
        public const UInt32 FT_BITS_8 = 8;
        public const UInt32 FT_STOP_BITS_1 = 0;
        public const UInt32 FT_PARITY_NONE = 0;
        public const UInt32 FT_FLOW_NONE = 0;
        public const UInt32 FT_PURGE_RX = 1;
        public const UInt32 FT_PURGE_TX = 2;
        public const UInt32 FT_OPEN_BY_SERIAL_NUMBER = 1;
        public const UInt32 FT_READ_BUFFER = 256;

        public static UInt32 FT_Ret;
        public static IntPtr ftHandle;
        public static UInt32 RxBytes;
        public static UInt32 TxBytes;
        public static UInt32 NumDevs;
        #endregion

        // Add a lock for thread safety in hardware access
        private readonly object _usbLock = new object();

        public override void Open ()
        {
            UInt32 result;
            lock (_usbLock)
            {
                result = USB_Open();
            }
            Console.WriteLine($"[PowerSupply] Open() called, result={result}");

            if (result == FT_OK)
                base.setConnected(true);
        }

        public override void Close ()
        {
            UInt32 result;
            lock (_usbLock)
            {
                result = USB_Close();
            }
            Console.WriteLine($"[PowerSupply] Close() called, result={result}");

            base.setConnected(false);
        }

        public UInt32 USB_Open ()
        {
            lock (_usbLock)
            {
                // Try to open the first device (single device scenario)
                if (FT_Open(0, ref ftHandle) != FT_OK)
                {
                    return 1;
                }
                // Set baud rate
                if (FT_SetBaudRate(ftHandle, 9600) != FT_OK)
                {
                    return 2;
                }
                // 8 data bits, 1 stop bit, no parity
                if (FT_SetDataCharacteristics(ftHandle, FT_BITS_8, FT_STOP_BITS_1, FT_PARITY_NONE) != FT_OK)
                {
                    return 3;
                }
                // No flow control
                if (FT_SetFlowControl(ftHandle, FT_FLOW_NONE, 0, 0) != FT_OK)
                {
                    return 4;
                }
                // 50ms read, 10ms write timeout
                if (FT_SetTimeouts(ftHandle, 50, 10) != FT_OK)
                {
                    return 5;
                }
                // Rx Clear
                if (FT_Purge(ftHandle, FT_PURGE_RX) != FT_OK)
                {
                    return 6;
                }
                // Tx Clear
                if (FT_Purge(ftHandle, FT_PURGE_TX) != FT_OK)
                {
                    return 7;
                }
                return FT_OK;
            }
        }

        public UInt32 USB_Close ()
        {
            lock (_usbLock)
            {
                if (FT_Close(ftHandle) != FT_OK)
                {
                    return 1;
                }
                return FT_OK;
            }
        }

        public UInt32 USB_Write (string data)
        {
            lock (_usbLock)
            {
                UInt32 buf = 0;
                if (FT_Write(ftHandle, data, (UInt32)(data.Length), ref buf) != FT_OK)
                {
                    return 1;
                }
                return FT_OK;
            }
        }

        public UInt32 USB_Read (ref string data)
        {
            lock (_usbLock)
            {
                UInt32 buf = 0;
                StringBuilder strRet = new StringBuilder((int)FT_READ_BUFFER);
                if (FT_Read(ftHandle, strRet, FT_READ_BUFFER, ref buf) != FT_OK)
                {
                    OnOperationCompleted(OperationType.USB_Read, false);
                    return 1;
                }
                if (buf > 0)
                {
                    string tmp = strRet.ToString();
                    data = tmp.Substring(0, (int)(buf - 1));
                }
                else
                {
                    OnOperationCompleted(OperationType.USB_Read, false);
                    return 1;
                }
                OnOperationCompleted(OperationType.USB_Read, true);
                return FT_OK;
            }
        }

        protected override int SendCommand (string data)
        {
            lock (_usbLock)
            {
                UInt32 buf = 0;
                FT_Ret = FT_Write(ftHandle, data, (UInt32)(data.Length), ref buf);
                return FT_Ret == FT_OK ? 0 : 1;
            }
        }
    }
}
