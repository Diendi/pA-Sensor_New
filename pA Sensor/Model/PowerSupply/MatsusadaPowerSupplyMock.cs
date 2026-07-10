using System;

namespace pA_Sensor.Model.PowerSupply
{
    /// <summary>
    /// Mock implementation of MatsusadaPowerSupply for development/testing without hardware.
    /// Outputs all sent data to the console.
    /// </summary>
    public class MatsusadaPowerSupplyMock : MatsusadaPowerSupplyBase
    {
        private readonly object _mockLock = new object();

        public override void Open ()
        {
            lock (_mockLock)
            {
                // Simulate the real USB_Open() logic with property names and values
                int ftHandle = 0;
                Console.WriteLine("[MOCK PowerSupply] Command: Open()");
                Console.WriteLine($"[MOCK PowerSupply] FT_Open(DeviceNumber: 0, ftHandle: {ftHandle})");
                Console.WriteLine($"[MOCK PowerSupply] FT_SetBaudRate(ftHandle: {ftHandle}, BaudRate: 9600)");
                Console.WriteLine($"[MOCK PowerSupply] FT_SetDataCharacteristics(ftHandle: {ftHandle}, WordLength: 8, StopBits: 0, Parity: 0)");
                Console.WriteLine($"[MOCK PowerSupply] FT_SetFlowControl(ftHandle: {ftHandle}, FlowControl: 0, XonChar: 0, XoffChar: 0)");
                Console.WriteLine($"[MOCK PowerSupply] FT_SetTimeouts(ftHandle: {ftHandle}, ReadTimeout: 50, WriteTimeout: 10)");
                Console.WriteLine($"[MOCK PowerSupply] FT_Purge(ftHandle: {ftHandle}, Mask: 1)");
                Console.WriteLine($"[MOCK PowerSupply] FT_Purge(ftHandle: {ftHandle}, Mask: 2)");

                base.setConnected(true);
            }
        }

        public override void Close ()
        {
            lock (_mockLock)
            {
                int ftHandle = 0;
                Console.WriteLine("[MOCK PowerSupply] Command: Close()");
                Console.WriteLine($"[MOCK PowerSupply] FT_Close(ftHandle: {ftHandle})");

                base.setConnected(false);
            }
        }

        protected override int SendCommand (string data)
        {
            lock (_mockLock)
            {
                Console.WriteLine("[MOCK PowerSupply] Command sent: " + data.Trim());
                return 0; // Always success
            }
        }
    }
}