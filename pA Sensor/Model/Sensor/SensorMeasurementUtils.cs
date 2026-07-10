using pA_Sensor.Model.Interfaces;
using System;
using System.Collections.Generic;

namespace pA_Sensor.Model.Sensor
{
    public class MeasurementEventArgs : EventArgs, IHasSessionGuid
    {
        public string SensorName { get; set; }
        public Guid SessionGuid { get; }
        public double TimeDeviation { get; set; } // Time deviation in seconds
        public double TimeDeviationPercentage { get; set; } // Percentage of time deviation in the measurement
        public MeasurementData LogData { get; set; }
        public MeasurementData PlotData { get; set; }
        public double InvalidCurrentPercentage { get; set; } // Percentage of invalid data points in the measurement
        public double InvalidVoltagePercentage { get; set; } // Percentage of invalid data points in the measurement
        public double AverageCurrent { get; set; }
        public double AverageVoltage { get; set; }
        public double[] VoltageLimits { get; set; } // Voltage limits for the measurement, ie [min, max]
        public double[] CurrentLimits { get; set; } // Current limits for the measurement, ie [min, max]

        public MeasurementEventArgs (Guid sessionGuid)
        {
            this.SessionGuid = sessionGuid;
        }
    }

    public struct MeasurementData
    {
        public double[] Time { get; set; }
        public double[] Voltage { get; set; }
        public double[] Current { get; set; }

        public MeasurementData (double[] time, double[] voltage, double[] current)
        {
            Time = time;
            Voltage = voltage;
            Current = current;
        }
    }

    /// <summary>
    /// Helper class for calculating a moving average (mean) over a fixed-size window.
    /// </summary>
    public class MovingAverageCalculator
    {
        private Queue<double> buffer;
        private int size;
        private double sum;
        public bool isFull => buffer.Count >= size;

        /// <summary>
        /// Initializes a new instance of the <see cref="MovingAverageCalculator"/> class.
        /// </summary>
        /// <param name="size">The window size for the moving average. Must be greater than 0.</param>
        public MovingAverageCalculator (int size = 1000)
        {
            this.size = size;
            buffer = new Queue<double>(size);
            sum = 0.0;
        }

        /// <summary>
        /// Adds a new value to the moving average buffer.
        /// Ignores NaN values.
        /// </summary>
        /// <param name="value">The value to add to the moving average.</param>
        public void AddValue (double value)
        {
            if (double.IsNaN(value))
                return; // Ignore NaN values

            if (buffer.Count == size)
            {
                sum -= buffer.Dequeue();
            }

            buffer.Enqueue(value);
            sum += value;
        }

        /// <summary>
        /// Gets the current mean of the values in the buffer.
        /// </summary>
        /// <returns>
        /// The mean of the values in the buffer.
        /// </returns>
        public double GetMean ()
        {
            return sum / buffer.Count;
        }

        /// <summary>
        /// Sets a new window size for the moving average.
        /// If the new size is smaller, removes the oldest values as needed.
        /// </summary>
        /// <param name="newSize">The new window size. Must be greater than 0.</param>
        /// <exception cref="ArgumentException">Thrown if <paramref name="newSize"/> is less than 1.</exception>
        public void SetSize (int newSize)
        {
            if (newSize < 1)
                throw new ArgumentException("Window size must be greater than 0.");
            while (buffer.Count > newSize)
            {
                sum -= buffer.Dequeue();
            }
            size = newSize;
        }

        /// <summary>
        /// Clears all values from the buffer and resets the sum.
        /// </summary>
        public void Clear ()
        {
            buffer.Clear();
            sum = 0.0;
        }
    }
}
