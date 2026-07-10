using pA_Sensor.Model.Communication.CommunicationCoordinator;
using pA_Sensor.Model.Communication.SerialParser;
using pA_Sensor.Model.Logger;
using pA_Sensor.Model.PlotManager;
using pA_Sensor.Model.PowerSupply;
using pA_Sensor.Model.Sensor;
using pA_Sensor.Model.Sensor.pA_Sensor.Presenter;
using pA_Sensor.Presenter;
using pA_Sensor.View;
using System;
using System.Windows.Forms;

namespace pA_Sensor
{
    internal static class Program
    {
        private const int TcpListenPort = 8080;

        /// <summary>
        /// Der Haupteinstiegspunkt für die Anwendung.
        /// </summary>
        [STAThread]
        static void Main ()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            // Create form
            var form = new MainForm();

            // --- Power supply selection logic ---
            // Set to true to use the mock (no hardware required)
            bool useMockPowerSupply = false;

            // Optionally, add logic to auto-detect hardware or use a config file/env var
            // Example: useMockPowerSupply = !HardwareIsAvailable();

            IPowerSupply powerSupply = useMockPowerSupply
                ? (IPowerSupply)new MatsusadaPowerSupplyMock()
                : new MatsusadaPowerSupply();

            // Create presenter with form and plot manager
            var parser = new TcpMeasurementDataParser();
            var com = new TcpCoordinator(TcpListenPort, parser);

            var presenter = new MainPresenter(
                form,
                new PlotManager(),
                new Logger(),
                com,
                new SensorManager(),
                powerSupply
            );

            com.Open("0.0.0.0", TcpListenPort);

            try
            {
                Application.Run(form);
            }
            finally
            {
                com.Close("0.0.0.0");
                com.Dispose();
            }
        }
    }
}
