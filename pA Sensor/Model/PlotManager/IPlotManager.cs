using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace pA_Sensor.Model.PlotManager
{

    /// <summary>
    /// Enum for plottable type selection.
    /// </summary>
    public enum PlottableType
    {
        SignalXY,
        DataLogger,
        DataStreamer,
        DataStreamerXY
    }

    public interface IPlotManager
    {
        void AddPlot (string plotId, Control targetControl, Dictionary<string, Control> subPlots, Dictionary<string, string> yAxisLabels = null);
        void ClearSeries (string plotId = null);
        void RemovePlot (string plotId);
        void SetLayout (Dictionary<string, Rectangle> layout);
        void UpdateSeries (
            string plotId,
            string subPlotId,
            double[] xData,
            double[] yData,
            string signalId = "default",
            PlottableType plottableType = PlottableType.SignalXY,
            bool isInFront = false,
            double lineWidth = 1,
            ScottPlot.Color? color = null
        );
        void UpdatePlotTitle (string plotId, string title);
        void RefreshPlot (string plotId);
        void SetAxisLinesToPlot (
            string plotId,
            string subPlotId,
            double[] values,
            ScottPlot.Color color = default,
            double lineWidth = 1
        );
    }
}