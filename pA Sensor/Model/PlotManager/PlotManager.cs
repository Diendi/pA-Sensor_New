using ScottPlot;
using ScottPlot.Plottables;
using ScottPlot.WinForms;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace pA_Sensor.Model.PlotManager
{

    /// <summary>
    /// Thread-safe implementation of IPlotManager using ScottPlot for data visualization.
    /// Manages multiple plots and their data series, supporting autoscaling and layout management.
    /// </summary>
    public class PlotManager : IPlotManager, IDisposable
    {
        /// <summary>
        /// The default refresh time, in milliseconds, for periodic operations or updates.
        /// </summary>
        /// <remarks>This value is used as the default interval for refreshing or updating certain
        /// operations.  Adjust this value as needed to suit the specific timing requirements of your
        /// application.</remarks>
        int refreshTimeInMs = 100;

        /// <summary>
        /// Represents a single plot and its associated data series and controls.
        /// </summary>
        private class PlotEntry
        {
            /// <summary>
            /// The main FormsPlot control for this plot.
            /// </summary>
            public FormsPlot MultiplotControl;

            /// <summary>
            /// Dictionary of subplot controls, keyed by subplot ID (e.g., "current", "voltage").
            /// </summary>
            public Dictionary<string, FormsPlot> SubplotControls = new Dictionary<string, FormsPlot>();

            /// <summary>
            /// For each subplot, a dictionary of DataLoggers keyed by signalId (e.g., "default", "average").
            /// </summary>
            public Dictionary<string, Dictionary<string, IPlottable>> Plottables = new Dictionary<string, Dictionary<string, IPlottable>>();

            /// <summary>
            /// Indicates whether this plot entry has been removed.
            /// Used to prevent updates during and after removal.
            /// </summary>
            public bool IsRemoved = false;

            /// <summary>
            /// Tracks which plottable is set for autoscaling for each subplot.
            /// </summary>
            public Dictionary<string, string> AutoscalePlottableKey = new Dictionary<string, string>();

            /// <summary>
            /// Tracks which plottable should be in the front after refresh.
            /// </summary>
            public Dictionary<string, string> FrontPlottableKey = new Dictionary<string, string>();
        }

        /// <summary>
        /// Dictionary of all managed plots, keyed by plot ID.
        /// </summary>
        private readonly Dictionary<string, PlotEntry> plots = new Dictionary<string, PlotEntry>();

        /// <summary>
        /// Lock object for thread-safe access to the plots dictionary and plot entries.
        /// </summary>
        private readonly object plotsLock = new object();

        // For distinguishing middle click from drag
        private System.Drawing.Point? middleMouseDownLocation = null;
        private DateTime? middleMouseDownTime = null;
        // Lock object for thread-safe access to middle mouse state
        private readonly object middleMouseLock = new object();

        // Dictionary to track the index of the currently selected plottable for each subplot
        private readonly Dictionary<string, Dictionary<string, int>> subplotPlottableIndex = new Dictionary<string, Dictionary<string, int>>();

        // Background refresh task and cancellation
        private readonly CancellationTokenSource refreshCts = new CancellationTokenSource();
        private readonly Task refreshTask;

        /// <summary>
        /// Constructor for PlotManager. Initializes the background task for auto-refresh.
        /// </summary>
        public PlotManager ()
        {
            // Start background task for auto-refresh
            refreshTask = Task.Run(() => AutoRefreshLoop(refreshCts.Token));
        }

        private void AutoRefreshLoop (CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                List<string> plotsToRefresh = new List<string>();
                lock (plotsLock)
                {
                    foreach (var plotKvp in plots)
                    {
                        var plotId = plotKvp.Key;
                        var entry = plotKvp.Value;
                        if (entry.IsRemoved)
                            continue;

                        bool hasNewData = false;
                        // Copy Plottables to avoid modification during enumeration
                        var plottablesCopy = entry.Plottables.ToList();
                        foreach (var subplotKvp in plottablesCopy)
                        {
                            // Copy inner dictionary to avoid modification during enumeration
                            var plottableDictCopy = subplotKvp.Value.ToList();
                            foreach (var plottableKvp in plottableDictCopy)
                            {
                                var plottable = plottableKvp.Value;
                                // Check HasNewData property
                                if (plottable != null)
                                {
                                    var prop = plottable.GetType().GetProperty("HasNewData");
                                    if (prop != null && prop.PropertyType == typeof(bool))
                                    {
                                        if ((bool)prop.GetValue(plottable))
                                        {
                                            hasNewData = true;
                                            break;
                                        }
                                    }
                                }
                            }
                            if (hasNewData)
                                break;
                        }
                        if (hasNewData)
                            plotsToRefresh.Add(plotId);
                    }
                }

                foreach (var plotId in plotsToRefresh)
                {
                    try
                    {
                        RefreshPlot(plotId);
                    }
                    catch
                    {
                        // Ignore exceptions from disposed controls, etc.
                    }
                }

                Thread.Sleep(refreshTimeInMs);
            }
        }

        /// <summary>
        /// Adds a new plot to the manager.
        /// </summary>
        /// <param name="plotId">Unique identifier for the plot. Used as the key in the plot manager.</param>
        /// <param name="targetControl">The main FormsPlot control to be used as the multiplot container. Must be a ScottPlot.FormsPlot.</param>
        /// <param name="subPlots">Dictionary of subplot controls, keyed by subplot ID (e.g., "current", "voltage"). Each value must be a ScottPlot.FormsPlot.</param>
        /// <param name="yAxisLabels">Optional dictionary of Y-axis labels for each subplot, keyed by subplot ID.</param>
        /// <exception cref="ArgumentException">Thrown if controls are not of type FormsPlot.</exception>
        public void AddPlot (string plotId, Control targetControl, Dictionary<string, Control> subPlots, Dictionary<string, string> yAxisLabels = null)
        {
            if (!(targetControl is FormsPlot multiplotControl))
                throw new ArgumentException("Target control must be a ScottPlot.FormsPlot", nameof(targetControl));

            lock (plotsLock)
            {
                if (!plots.ContainsKey(plotId))
                {
                    var plotEntry = new PlotEntry();
                    plotEntry.MultiplotControl = multiplotControl;
                    plots.Add(plotId, plotEntry);

                    // Remove ScottPlot's default single-click autoscale
                    var removeAction = multiplotControl.UserInputProcessor.UserActionResponses[4];
                    multiplotControl.UserInputProcessor.UserActionResponses.Remove(removeAction);

                    // Restore multiplot-level event handlers
                    multiplotControl.MouseDown += autoScaleMouseDownHandler;
                    multiplotControl.MouseUp += autoScaleMouseUpHandler;
                    multiplotControl.MouseDown += disableAutoScaleHandler;
                    multiplotControl.MouseWheel += disableAutoScaleHandler;

                    // Remove the default plot from the multiplot container
                    multiplotControl.Multiplot.RemovePlot(multiplotControl.Plot);
                }

                int subplotIndex = 0;
                foreach (var kvp in subPlots)
                {
                    if (!(kvp.Value is FormsPlot formsPlot))
                        throw new ArgumentException("Subplot control must be a ScottPlot.FormsPlot", nameof(kvp.Value));
                    plots[plotId].SubplotControls[kvp.Key] = formsPlot;
                    var subPlotKey = kvp.Key;

                    // Set title for first subplot only, others have no title
                    if (subplotIndex == 0)
                        formsPlot.Plot.Title(plotId);
                    else
                        formsPlot.Plot.Title(""); // No title for subsequent subplots

                    formsPlot.Plot.XLabel("Time (s)");
                    if (yAxisLabels != null && yAxisLabels.TryGetValue(subPlotKey, out var yAxisLabel))
                        formsPlot.Plot.YLabel(yAxisLabel);
                    multiplotControl.Multiplot.AddPlot(formsPlot.Plot);

                    // use a fixed amount of pixel padding on each side
                    PixelPadding padding = new PixelPadding(100, 50, 50, 50);
                    formsPlot.Plot.Layout.Fixed(padding);

                    // Initialize the autoscale key for this subplot
                    plots[plotId].AutoscalePlottableKey[subPlotKey] = "default";

                    subplotIndex++;
                }

                // Share X axes among all subplots
                multiplotControl.Multiplot.SharedAxes.ShareX(multiplotControl.Multiplot.GetPlots());
                multiplotControl.Refresh();
            }
        }

        /// <summary>
        /// Updates or creates a data series for a given plot and subplot using the selected plottable type.
        /// Thread-safe and marshals UI updates to the UI thread if necessary.
        /// If the plot is being removed, this method will return early and not update the plot.
        /// </summary>
        /// <param name="plotId">The plot ID. Must match the ID used in AddPlot.</param>
        /// <param name="subPlotId">The subplot ID (e.g., "current", "voltage"). Must match the key used in AddPlot's subPlots.</param>
        /// <param name="xData">X-axis data (typically time).</param>
        /// <param name="yData">Y-axis data (measurement values).</param>
        /// <param name="signalId">The signalId for the DataLogger (e.g., "default", "average").</param>
        /// <param name="plottableType">The type of plottable to use (SignalXY, DataLogger, etc).</param>
        /// <param name="lineWidth">Line width for the plot.</param>
        /// <param name="color">Optional color for the plottable.</param>
        public void UpdateSeries (
            string plotId,
            string subPlotId,
            double[] xData,
            double[] yData,
            string signalId = "default",
            PlottableType plottableType = PlottableType.SignalXY,
            bool isInFront = false,
            double lineWidth = 1,
            ScottPlot.Color? color = null)
        {
            EnsureAscendingData(ref xData, ref yData);

            PlotEntry entry;
            lock (plotsLock)
            {
                if (!plots.TryGetValue(plotId, out entry) || entry.IsRemoved)
                    return;
            }

            var control = entry.MultiplotControl;

            void UpdatePlot ()
            {
                if (control.IsDisposed || control.Disposing)
                    return;

                lock (plotsLock)
                {
                    if (entry.IsRemoved)
                        return;

                    if (entry.SubplotControls.TryGetValue(subPlotId, out var subPlot))
                    {
                        if (subPlot.IsDisposed || subPlot.Disposing)
                            return;

                        // Thread-safe access to Plottables
                        if (!entry.Plottables.ContainsKey(subPlotId))
                            entry.Plottables[subPlotId] = new Dictionary<string, IPlottable>();

                        // Before adding a new plottable, store the count
                        int prevCount = entry.Plottables[subPlotId].Count;

                        // Remove and re-add for SignalXY to ensure legend is updated and no duplicates
                        if (plottableType == PlottableType.SignalXY)
                        {
                            if (entry.Plottables[subPlotId].TryGetValue(signalId, out var oldPlottable) && oldPlottable is SignalXY)
                            {
                                var signalXY = entry.Plottables[subPlotId][signalId] as SignalXY;
                                if (!color.HasValue)
                                    color = signalXY.Color;

                                subPlot.Plot.Remove(oldPlottable);
                                entry.Plottables[subPlotId].Remove(signalId);
                            }

                            if (xData.Length > 0 && yData.Length > 0)
                            {
                                var newPlottable = subPlot.Plot.Add.SignalXY(xData, yData);
                                newPlottable.LegendText = subPlotId;
                                newPlottable.LineWidth = (float)lineWidth;
                                if (color.HasValue)
                                    newPlottable.Color = color.Value;
                                entry.Plottables[subPlotId][signalId] = newPlottable;

                                // Only set autoscale if this is the first plottable added
                                if (prevCount == 0)
                                    entry.AutoscalePlottableKey[subPlotId] = signalId;

                                if (isInFront)
                                {
                                    entry.FrontPlottableKey[subPlotId] = signalId;
                                }
                            }
                        }
                        else if (plottableType == PlottableType.DataLogger)
                        {
                            DataLogger logger;
                            if (!entry.Plottables[subPlotId].ContainsKey(signalId) || !(entry.Plottables[subPlotId][signalId] is DataLogger))
                            {
                                if (entry.Plottables[subPlotId].ContainsKey(signalId))
                                {
                                    subPlot.Plot.Remove(entry.Plottables[subPlotId][signalId]);
                                    entry.Plottables[subPlotId].Remove(signalId);
                                }
                                logger = subPlot.Plot.Add.DataLogger();
                                logger.ManageAxisLimits = false;
                                entry.Plottables[subPlotId][signalId] = logger;
                            }
                            else
                            {
                                logger = (DataLogger)entry.Plottables[subPlotId][signalId];
                            }

                            if (xData.Length > 0 && yData.Length > 0)
                            {
                                if (logger.Data.GetRangeX().Max > xData[0])
                                    logger.Clear();
                                logger.Add(xData, yData);
                                logger.LegendText = signalId == "default" ? subPlotId : signalId;
                                logger.LineWidth = (float)lineWidth;
                                if (color.HasValue)
                                    logger.Color = color.Value;

                                // Only set autoscale if this is the first plottable added
                                if (prevCount == 0)
                                    entry.AutoscalePlottableKey[subPlotId] = signalId;

                                if (isInFront)
                                {
                                    entry.FrontPlottableKey[subPlotId] = signalId;
                                }
                            }
                        }
                        else if (plottableType == PlottableType.DataStreamer)
                        {
                            DataStreamer streamer;
                            if (!entry.Plottables[subPlotId].ContainsKey(signalId) || !(entry.Plottables[subPlotId][signalId] is DataStreamer))
                            {
                                if (entry.Plottables[subPlotId].ContainsKey(signalId))
                                {
                                    subPlot.Plot.Remove(entry.Plottables[subPlotId][signalId]);
                                    entry.Plottables[subPlotId].Remove(signalId);
                                }
                                streamer = subPlot.Plot.Add.DataStreamer(125000);
                                entry.Plottables[subPlotId][signalId] = streamer;
                            }
                            else
                            {
                                streamer = (DataStreamer)entry.Plottables[subPlotId][signalId];
                            }

                            if (xData.Length > 1 && yData.Length > 0)
                            {
                                if (streamer.Data.SamplePeriod != xData[1] - xData[0])
                                    streamer.Data.SamplePeriod = xData[1] - xData[0];
                                streamer.Add(yData);
                                streamer.LegendText = signalId == "default" ? subPlotId : signalId;
                                if (color.HasValue)
                                    streamer.Color = color.Value;

                                // Only set autoscale if this is the first plottable added
                                if (prevCount == 0)
                                    entry.AutoscalePlottableKey[subPlotId] = signalId;

                                if (isInFront)
                                {
                                    entry.FrontPlottableKey[subPlotId] = signalId;
                                }
                            }
                        }
                        else if (plottableType == PlottableType.DataStreamerXY)
                        {
                            DataStreamerXY streamerXY;
                            if (!entry.Plottables[subPlotId].ContainsKey(signalId) || !(entry.Plottables[subPlotId][signalId] is DataStreamerXY))
                            {
                                if (entry.Plottables[subPlotId].ContainsKey(signalId))
                                {
                                    subPlot.Plot.Remove(entry.Plottables[subPlotId][signalId]);
                                    entry.Plottables[subPlotId].Remove(signalId);
                                }
                                streamerXY = subPlot.Plot.Add.DataStreamerXY(125000);
                                entry.Plottables[subPlotId][signalId] = streamerXY;
                            }
                            else
                            {
                                streamerXY = (DataStreamerXY)entry.Plottables[subPlotId][signalId];
                            }

                            if (xData.Length > 0 && yData.Length > 0)
                            {
                                for (int i = 0; i < xData.Length; i++)
                                    streamerXY.Add(xData[i], yData[i]);
                                streamerXY.LegendText = signalId == "default" ? subPlotId : signalId;
                                if (color.HasValue)
                                    streamerXY.Color = color.Value;

                                // Only set autoscale if this is the first plottable added
                                if (prevCount == 0)
                                    entry.AutoscalePlottableKey[subPlotId] = signalId;

                                if (isInFront)
                                {
                                    entry.FrontPlottableKey[subPlotId] = signalId;
                                }
                            }
                        }
                    }
                }
            }

            try
            {
                if (control.InvokeRequired)
                {
                    if (!control.IsDisposed && !control.Disposing)
                        control.Invoke((MethodInvoker)UpdatePlot);
                }
                else
                {
                    UpdatePlot();
                }
            }
            catch (ObjectDisposedException)
            {
                // The control was disposed between the check and the update; ignore safely.
            }
        }

        private static void EnsureAscendingData (ref double[] xData, ref double[] yData)
        {
            if (xData == null || yData == null || xData.Length == 0 || yData.Length == 0)
                return;

            int count = Math.Min(xData.Length, yData.Length);
            int startIndex = 0;

            for (int i = 1; i < count; i++)
            {
                if (xData[i] <= xData[i - 1])
                    startIndex = i;
            }

            if (startIndex == 0 && count == xData.Length && count == yData.Length)
                return;

            var sanitizedX = new List<double>(count - startIndex);
            var sanitizedY = new List<double>(count - startIndex);
            double previousX = double.NegativeInfinity;

            for (int i = startIndex; i < count; i++)
            {
                double x = xData[i];
                if (double.IsNaN(x) || double.IsInfinity(x) || x <= previousX)
                    continue;

                sanitizedX.Add(x);
                sanitizedY.Add(yData[i]);
                previousX = x;
            }

            xData = sanitizedX.ToArray();
            yData = sanitizedY.ToArray();
        }

        /// <summary>
        /// Removes a plot and all its subplots by its ID.
        /// Thread-safe and marshals UI updates to the UI thread if necessary.
        /// Also unsubscribes all event handlers to prevent memory leaks.
        /// While the plot is being removed, all update operations are disabled for this plot.
        /// </summary>
        /// <param name="plotId">The plot ID to remove. Must match the ID used in AddPlot.</param>
        public void RemovePlot (string plotId)
        {
            PlotEntry entry;
            lock (plotsLock)
            {
                if (!plots.TryGetValue(plotId, out entry))
                    return;
                entry.IsRemoved = true; // Mark as removed before taking out of dictionary
                plots.Remove(plotId);
            }

            var control = entry.MultiplotControl;

            void Remove ()
            {
                // Restore multiplot-level event handler detachment
                control.MouseDown -= autoScaleMouseDownHandler;
                control.MouseUp -= autoScaleMouseUpHandler;
                control.MouseClick -= disableAutoScaleHandler;
                control.MouseWheel -= disableAutoScaleHandler;

                lock (plotsLock)
                {
                    // Remove all plottables from all subplots
                    foreach (var subplotKvp in entry.SubplotControls)
                    {
                        var subplot = subplotKvp.Value;
                        subplot.Plot.Clear();
                        subplot.Refresh();
                        subplot.Dispose(); // Dispose FormsPlot control
                    }
                    entry.SubplotControls.Clear();
                    entry.Plottables.Clear();
                    entry.AutoscalePlottableKey.Clear();
                    entry.FrontPlottableKey.Clear();
                }

                control.Plot.Clear();
                control.Refresh();
                control.Dispose(); // Dispose main FormsPlot control
            }

            if (control.InvokeRequired)
            {
                control.Invoke((MethodInvoker)Remove);
            }
            else
            {
                Remove();
            }
        }

        /// <summary>
        /// Clears all data series from the specified plot and its subplots.
        /// If plotId is null or empty, clears all plots.
        /// Thread-safe and marshals UI updates to the UI thread if necessary.
        /// </summary>
        /// <param name="plotId">The plot ID to clear. If null or empty, all plots are cleared.</param>
        public void ClearSeries (string plotId = null)
        {
            List<PlotEntry> entriesToClear = new List<PlotEntry>();

            lock (plotsLock)
            {
                if (string.IsNullOrEmpty(plotId))
                {
                    foreach (var entry in plots.Values)
                    {
                        if (!entry.IsRemoved)
                            entriesToClear.Add(entry);
                    }
                }
                else
                {
                    if (plots.TryGetValue(plotId, out var entry) && !entry.IsRemoved)
                        entriesToClear.Add(entry);
                }
            }

            foreach (var entry in entriesToClear)
            {
                var control = entry.MultiplotControl;

                void Clear ()
                {
                    lock (plotsLock)
                    {
                        // Remove all plottables from all subplots, regardless of type
                        foreach (var subplotKvp in entry.SubplotControls)
                        {
                            var subplot = subplotKvp.Value;
                            subplot.Plot.Clear();
                            subplot.Refresh();
                        }

                        // Clear the Plottables dictionary so new plottables are created on next UpdateSeries
                        entry.Plottables.Clear();

                        // Also clear autoscale and front plottable keys
                        entry.AutoscalePlottableKey.Clear();
                        entry.FrontPlottableKey.Clear();
                    }

                    control.Refresh();
                }

                if (control.InvokeRequired)
                {
                    control.Invoke((MethodInvoker)Clear);
                }
                else
                {
                    Clear();
                }
            }
        }

        /// <summary>
        /// Sets the screen layout (bounds) of all managed plots.
        /// Thread-safe and marshals UI updates to the UI thread if necessary.
        /// </summary>
        /// <param name="layout">
        /// Dictionary mapping plot IDs to their desired screen rectangles.
        /// Each key must match a plot ID used in AddPlot.
        /// Each value is a System.Drawing.Rectangle specifying the bounds for the plot control.
        /// </param>
        public void SetLayout (Dictionary<string, System.Drawing.Rectangle> layout)
        {
            List<KeyValuePair<string, PlotEntry>> entries;
            lock (plotsLock)
            {
                entries = new List<KeyValuePair<string, PlotEntry>>();
                foreach (var kvp in layout)
                {
                    if (plots.TryGetValue(kvp.Key, out var entry) && !entry.IsRemoved)
                        entries.Add(new KeyValuePair<string, PlotEntry>(kvp.Key, entry));
                }
            }

            foreach (var kvp in entries)
            {
                var control = kvp.Value.MultiplotControl;
                var rect = layout[kvp.Key];

                void SetBounds ()
                {
                    control.Bounds = rect;
                }

                if (control.InvokeRequired)
                {
                    control.Invoke((MethodInvoker)SetBounds);
                }
                else
                {
                    SetBounds();
                }
            }
        }

        /// <summary>
        /// Helper to find the plotId (key) for a given FormsPlot instance.
        /// This method is not thread-safe and should be called only from code that already holds the plotsLock.
        /// </summary>
        /// <param name="plot">The FormsPlot instance to look up.</param>
        /// <returns>The plotId if found, otherwise null.</returns>
        private string GetPlotIdForFormsPlot (FormsPlot plot)
        {
            foreach (var kvp in plots)
            {
                if (kvp.Value.MultiplotControl == plot)
                    return kvp.Key;
                if (kvp.Value.SubplotControls != null && kvp.Value.SubplotControls.ContainsValue(plot))
                    return kvp.Key;
            }
            return null;
        }

        /// <summary>
        /// Helper to find the subPlotId (key) for a given FormsPlot instance.
        /// This method is not thread-safe and should be called only from code that already holds the plotsLock.
        /// </summary>
        /// <param name="plotId">The parent plotId.</param>
        /// <param name="plot">The FormsPlot instance to look up.</param>
        /// <returns>The subPlotId if found, otherwise null.</returns>
        private string GetSubPlotIdForFormsPlot (string plotId, FormsPlot plot)
        {
            if (plots.TryGetValue(plotId, out var entry))
            {
                foreach (var kvp in entry.SubplotControls)
                {
                    if (kvp.Value == plot)
                        return kvp.Key;
                }
            }
            return null;
        }

        /// <summary>
        /// Handles mouse down events to record the position and time for middle mouse button.
        /// Used for distinguishing between a click and a drag for autoscale logic.
        /// Thread-safe: uses middleMouseLock.
        /// </summary>
        /// <param name="sender">The event sender (FormsPlot).</param>
        /// <param name="e">Mouse event arguments.</param>
        private void autoScaleMouseDownHandler (object sender, MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Middle)
            {
                lock (middleMouseLock)
                {
                    middleMouseDownLocation = e.Location;
                    middleMouseDownTime = DateTime.Now;
                }
            }
        }

        /// <summary>
        /// Handles mouse up events for enabling autoscale on a specific subplot if it was a click (not a drag).
        /// Cycles through plottables for the subplot and updates AutoscalePlottableKey[subPlotId].
        /// Thread-safe: uses middleMouseLock.
        /// </summary>
        /// <param name="sender">The event sender (FormsPlot).</param>
        /// <param name="e">Mouse event arguments.</param>
        private void autoScaleMouseUpHandler (object sender, MouseEventArgs e)
        {
            bool shouldCheck = false;
            System.Drawing.Point? downLocation = null;
            DateTime? downTime = null;

            if (e.Button == MouseButtons.Middle)
            {
                lock (middleMouseLock)
                {
                    if (middleMouseDownLocation.HasValue && middleMouseDownTime.HasValue)
                    {
                        downLocation = middleMouseDownLocation;
                        downTime = middleMouseDownTime;
                        shouldCheck = true;
                    }
                }
            }

            if (shouldCheck && downLocation.HasValue && downTime.HasValue)
            {
                // Calculate distance and time between down and up
                double distance = Math.Sqrt(
                                Math.Pow(e.Location.X - downLocation.Value.X, 2) +
                                Math.Pow(e.Location.Y - downLocation.Value.Y, 2));
                double elapsedMs = (DateTime.Now - downTime.Value).TotalMilliseconds;

                // Get plotId of the clicked plot
                if (sender is FormsPlot clickedPlot)
                {
                    string plotId;
                    lock (plotsLock)
                    {
                        plotId = GetPlotIdForFormsPlot(clickedPlot);
                    }
                    if (plotId == null)
                    {
                        lock (middleMouseLock)
                        {
                            middleMouseDownLocation = null;
                            middleMouseDownTime = null;
                        }
                        return;
                    }

                    PlotEntry entry;
                    lock (plotsLock)
                    {
                        if (!plots.TryGetValue(plotId, out entry) || entry.IsRemoved)
                        {
                            lock (middleMouseLock)
                            {
                                middleMouseDownLocation = null;
                                middleMouseDownTime = null;
                            }
                            return;
                        }
                    }

                    // Thresholds: max 5 pixels movement, max 500ms for a click
                    bool autoScale = (distance < 5 && elapsedMs < 500);
                    if (!autoScale)
                    {
                        lock (plotsLock)
                        {
                            foreach (var subPlotId in plots[plotId].SubplotControls.Keys)
                            {
                                // Set AutoscalePlottableKey for this subplot to null or string.Empty
                                entry.AutoscalePlottableKey[subPlotId] = string.Empty;
                            }
                        }

                        lock (middleMouseLock)
                        {
                            middleMouseDownLocation = null;
                            middleMouseDownTime = null;
                        }
                        return; // Not a click, ignore
                    }

                    void DoAutoScale ()
                    {
                        try
                        {
                            foreach (var subPlotId in entry.SubplotControls.Keys)
                            {
                                var keys = entry.Plottables[subPlotId].Keys.ToList();
                                int currentIdx = 0;
                                if (entry.AutoscalePlottableKey.ContainsKey(subPlotId) && !string.IsNullOrEmpty(entry.AutoscalePlottableKey[subPlotId]))
                                    currentIdx = keys.IndexOf(entry.AutoscalePlottableKey[subPlotId]);
                                // Cycle to next
                                int nextIdx = (currentIdx + 1) % keys.Count;
                                var nextKey = keys[nextIdx];
                                entry.AutoscalePlottableKey[subPlotId] = nextKey;
                            }
                            RefreshPlot(plotId);
                        }
                        catch
                        {
                            // Ignore exceptions from disposed controls, etc. or when trying to autoscale a plot that has no entries.
                        }
                    }
                    if (clickedPlot.InvokeRequired)
                        clickedPlot.Invoke((MethodInvoker)DoAutoScale);
                    else
                        DoAutoScale();
                }
                // Reset state
                lock (middleMouseLock)
                {
                    middleMouseDownLocation = null;
                    middleMouseDownTime = null;
                }
            }
        }

        /// <summary>
        /// Disables autoscale for the clicked subplot when the left or right mouse button is clicked,
        /// or when the mouse wheel is used. Sets AutoscalePlottableKey[subPlotId] to null or string.Empty.
        /// </summary>
        /// <param name="sender">The event sender (FormsPlot).</param>
        /// <param name="e">Mouse event arguments.</param>
        private void disableAutoScaleHandler (object sender, MouseEventArgs e)
        {
            if (sender is FormsPlot clickedPlot)
            {
                string plotId;
                lock (plotsLock)
                {
                    plotId = GetPlotIdForFormsPlot(clickedPlot);
                }
                if (plotId == null)
                    return;

                // Disable autoscale on left/right click or any mouse wheel event
                if (e.Button == MouseButtons.Left || e.Button == MouseButtons.Right || e is HandledMouseEventArgs)
                {
                    lock (plotsLock)
                    {
                        foreach (var subPlotId in plots[plotId].SubplotControls.Keys)
                        {
                            if (!plots.TryGetValue(plotId, out var entry) || entry.IsRemoved)
                                return;

                            // Set AutoscalePlottableKey for this subplot to null or string.Empty
                            entry.AutoscalePlottableKey[subPlotId] = string.Empty;
                        }
                    }
                }
            }
        }

        /// <summary>
        /// Updates the title of the first subplot within the specified plot.
        /// </summary>
        /// <remarks>If the specified plot does not exist, has been removed, or the associated control is
        /// disposed,  the method will exit without making any changes. The method ensures thread safety and handles 
        /// cross-thread updates if required.</remarks>
        /// <param name="plotId">The unique identifier of the plot whose title is to be updated.</param>
        /// <param name="title">The new title to set for the first subplot of the plot.</param>
        public void UpdatePlotTitle (string plotId, string title)
        {
            PlotEntry entry;
            lock (plotsLock)
            {
                if (!plots.TryGetValue(plotId, out entry) || entry.IsRemoved)
                    return;
            }
            var control = entry.MultiplotControl;

            void UpdateTitle ()
            {
                if (control.IsDisposed || control.Disposing)
                    return;
                lock (plotsLock)
                {
                    if (entry.IsRemoved)
                        return;
                }
                // Update the title of the first subplot (if any)
                if (entry.SubplotControls.Count > 0)
                {
                    var firstSubplot = entry.SubplotControls.Values.GetEnumerator();
                    if (firstSubplot.MoveNext())
                    {
                        firstSubplot.Current.Plot.Title(title);
                        firstSubplot.Current.Refresh();
                    }
                }
                control.Refresh();
            }

            if (control.InvokeRequired)
                control.Invoke((MethodInvoker)UpdateTitle);
            else
                UpdateTitle();
        }

        /// <summary>
        /// Refreshes the specified plot and its associated subplots, ensuring the display is updated and any necessary
        /// auto-scaling is performed.
        /// </summary>
        /// <remarks>This method updates the specified plot and its subplots by performing any required
        /// auto-scaling and refreshing the display. If the plot has been removed or the associated control is disposed,
        /// the method exits without performing any actions. Thread safety is ensured by locking access to shared
        /// resources.  If the associated control requires invocation on the UI thread, the refresh operation is invoked
        /// accordingly.</remarks>
        /// <param name="plotId">The unique identifier of the plot to refresh. Must not be null or empty.</param>
        public void RefreshPlot (string plotId)
        {
            PlotEntry entry;
            lock (plotsLock)
            {
                if (!plots.TryGetValue(plotId, out entry) || entry.IsRemoved)
                    return;
            }
            var control = entry.MultiplotControl;
            void Refresh ()
            {
                if (control.IsDisposed || control.Disposing)
                    return;
                lock (plotsLock)
                {
                    if (entry.IsRemoved)
                        return;
                }

                foreach (var kvp in entry.SubplotControls)
                {
                    var subPlotId = kvp.Key;
                    var subPlot = kvp.Value;
                    // Only autoscale if a valid key is set
                    if (entry.AutoscalePlottableKey.TryGetValue(subPlotId, out var autoScaleId) &&
                        !string.IsNullOrEmpty(autoScaleId) &&
                        entry.Plottables.ContainsKey(subPlotId) &&
                        entry.Plottables[subPlotId].ContainsKey(autoScaleId))
                    {
                        RemoveAllPlottablesButOne(plotId, subPlotId, autoScaleId);
                        subPlot.Plot.Axes.AutoScale();
                    }
                }

                foreach (var kvp in entry.SubplotControls)
                {
                    var subPlotId = kvp.Key;
                    var subPlot = kvp.Value;

                    subPlot.Refresh();

                    if (entry.FrontPlottableKey.TryGetValue(subPlotId, out var frontPlottableId))
                    {
                        BringPlottableToFront(plotId, subPlotId, frontPlottableId);
                    }
                    else
                    {
                        BringPlottableToFront(plotId, subPlotId, "default");
                    }
                }
                control.Refresh();
            }
            if (control.InvokeRequired)
                control.Invoke((MethodInvoker)Refresh);
            else
                Refresh();
        }

        /// <summary>
        /// Removes all plottables from a subplot's Plot except the one specified by its signalId.
        /// Does NOT remove them from the Plottables dictionary, so all signals can be added back later.
        /// Thread-safe and marshals UI updates to the UI thread if necessary.
        /// </summary>
        /// <param name="plotId">The plot ID.</param>
        /// <param name="subPlotId">The subplot ID.</param>
        /// <param name="signalId">The signalId of the plottable to keep.</param>
        public void RemoveAllPlottablesButOne (string plotId, string subPlotId, string signalId)
        {
            PlotEntry entry;
            lock (plotsLock)
            {
                if (!plots.TryGetValue(plotId, out entry) || entry.IsRemoved)
                    return;
            }

            var control = entry.MultiplotControl;

            void RemoveOthers ()
            {
                lock (plotsLock)
                {
                    if (entry.SubplotControls.TryGetValue(subPlotId, out var subPlot))
                    {
                        if (!entry.Plottables.ContainsKey(subPlotId))
                            return;

                        var plottables = entry.Plottables[subPlotId];
                        // Remove all plottables from the plot except the one with signalId
                        foreach (var kvp in plottables)
                        {
                            if (kvp.Key != signalId && kvp.Value is HorizontalLine == false)
                            {
                                subPlot.Plot.Remove(kvp.Value);
                            }
                        }
                        subPlot.Refresh();
                    }
                }
            }

            if (control.InvokeRequired)
                control.Invoke((MethodInvoker)RemoveOthers);
            else
                RemoveOthers();
        }

        /// <summary>
        /// Brings the specified plottable to the front by removing and re-adding all plottables,
        /// ensuring each is present exactly once, with the selected signalId added last.
        /// Thread-safe and marshals UI updates to the UI thread if necessary.
        /// </summary>
        /// <param name="plotId">The plot ID.</param>
        /// <param name="subPlotId">The subplot ID.</param>
        /// <param name="signalId">The signalId of the plottable to bring to the front.</param>
        public void BringPlottableToFront (string plotId, string subPlotId, string signalId)
        {
            PlotEntry entry;
            lock (plotsLock)
            {
                if (!plots.TryGetValue(plotId, out entry) || entry.IsRemoved)
                    return;
            }

            var control = entry.MultiplotControl;

            void BringToFront ()
            {
                lock (plotsLock)
                {
                    if (entry.SubplotControls.TryGetValue(subPlotId, out var subPlot))
                    {
                        if (!entry.Plottables.ContainsKey(subPlotId))
                            return;

                        var plottables = entry.Plottables[subPlotId];
                        if (!plottables.ContainsKey(signalId))
                            return;

                        // Remove all plottables from the subplot
                        foreach (var plottable in plottables.Values)
                        {
                            if (plottable is HorizontalLine == false)
                                subPlot.Plot.Remove(plottable);
                        }

                        // Add all plottables except the selected one
                        foreach (var kvp in plottables)
                        {
                            if (kvp.Value is HorizontalLine == false)
                                if (kvp.Key != signalId)
                                    subPlot.Plot.PlottableList.Add(kvp.Value);
                        }
                        // Add the selected plottable last
                        subPlot.Plot.PlottableList.Add(plottables[signalId]);
                    }
                }
            }

            if (control.InvokeRequired)
                control.Invoke((MethodInvoker)BringToFront);
            else
                BringToFront();
        }

        /// <summary>
        /// Disposes the PlotManager, stopping the background refresh task and cleaning up resources.
        /// </summary>
        public void Dispose ()
        {
            refreshCts.Cancel();
            try
            {
                refreshTask.Wait(500);
            }
            catch { }
            refreshCts.Dispose();
        }


        public void SetAxisLinesToPlot (string plotId, string subPlotId, double[] values, Color color = default, double lineWidth = 1)
        {
            PlotEntry entry;
            FormsPlot control;

            // Safely get the plot entry under lock
            lock (plotsLock)
            {
                if (!plots.TryGetValue(plotId, out entry) || entry.IsRemoved)
                    return;

                control = entry.MultiplotControl;
            }

            // Local method to add axis lines to the specified subplot
            void AddAxisLine ()
            {
                if (control.IsDisposed || control.Disposing)
                    return;

                lock (plotsLock)
                {
                    // Re-check entry status under lock
                    if (entry.IsRemoved || !entry.SubplotControls.TryGetValue(subPlotId, out var subPlot))
                        return;

                    // Remove all existing horizontal lines
                    var existingLines = subPlot.Plot.GetPlottables().OfType<HorizontalLine>().ToList();
                    foreach (var line in existingLines)
                    {
                        subPlot.Plot.Remove(line);
                    }

                    // Add new horizontal lines at specified values
                    foreach (var value in values)
                    {
                        var line = subPlot.Plot.Add.HorizontalLine(value, (float)lineWidth, color);
                        line.EnableAutoscale = false; // Disable autoscale for these lines
                    }

                    // Refresh the subplot to reflect changes
                    subPlot.Refresh();
                }
            }

            // Invoke on UI thread if required
            if (control.InvokeRequired)
                control.Invoke((MethodInvoker)AddAxisLine);
            else
                AddAxisLine();
        }

    }
}
