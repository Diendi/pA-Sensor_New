using System;
using System.Collections.Generic;

namespace pA_Sensor.Model.DataUtils
{
    public static class DataUtils
    {
        public static void FormatMeasurementValue (ref double value, ref string unit)
        {
            int exponent = 0;
            while (Math.Abs(value) < 0.5)
            {
                value *= 1000;
                exponent -= 3;
                if (exponent <= -15)
                {
                    break;
                }
            }
            while (Math.Abs(value) > 500)
            {
                value *= 0.001;
                exponent += 3;
                if (exponent >= 15)
                {
                    break;
                }
            }

            switch (exponent)
            {
                case 15:
                    unit = "P" + unit;
                    break;
                case 12:
                    unit = "T" + unit;
                    break;
                case 9:
                    unit = "G" + unit;
                    break;
                case 6:
                    unit = "M" + unit;
                    break;
                case 3:
                    unit = "k" + unit;
                    break;
                case 0:
                    unit = "" + unit;
                    break;
                case -3:
                    unit = "m" + unit;
                    break;
                case -6:
                    unit = "u" + unit;
                    break;
                case -9:
                    unit = "n" + unit;
                    break;
                case -12:
                    unit = "p" + unit;
                    break;
                case -15:
                    unit = "f" + unit;
                    break;
                default:
                    throw new ArgumentOutOfRangeException();
            }
        }

        //thanks to https://www.picotech.com/support/viewtopic.php?t=25301  
        public static List<Tuple<double, double>> Downsample (List<Tuple<double, double>> data, int threshold)
        {
            int dataLength = data.Count;
            if (threshold >= dataLength || threshold == 0)
                return data; // Nothing to do  

            List<Tuple<double, double>> sampled = new List<Tuple<double, double>>(threshold);

            // Bucket size. Leave room for start and end data points  
            double every = (double)(dataLength - 2) / (threshold - 2);

            int a = 0;
            var maxAreaPoint = Tuple.Create(0.0, 0.0);
            int nextA = 0;

            sampled.Add(data[a]); // Always add the first point  

            for (int i = 0; i < threshold - 2; i++)
            {
                // Calculate point average for next bucket (containing c)  
                double avgX = 0;
                double avgY = 0;
                int avgRangeStart = (int)(Math.Floor((i + 1) * every) + 1);
                int avgRangeEnd = (int)(Math.Floor((i + 2) * every) + 1);
                avgRangeEnd = avgRangeEnd < dataLength ? avgRangeEnd : dataLength;

                int avgRangeLength = avgRangeEnd - avgRangeStart;

                for (; avgRangeStart < avgRangeEnd; avgRangeStart++)
                {
                    avgX += data[avgRangeStart].Item1; // * 1 enforces Number (value may be Date)  
                    avgY += data[avgRangeStart].Item2;
                }
                avgX /= avgRangeLength;

                avgY /= avgRangeLength;

                // Get the range for this bucket  
                int rangeOffs = (int)(Math.Floor((i + 0) * every) + 1);
                int rangeTo = (int)(Math.Floor((i + 1) * every) + 1);

                // Point a  
                double pointAx = data[a].Item1; // enforce Number (value may be Date)  
                double pointAy = data[a].Item2;

                double maxArea = -1;

                for (; rangeOffs < rangeTo; rangeOffs++)
                {
                    // Calculate triangle area over three buckets  
                    double area = Math.Abs((pointAx - avgX) * (data[rangeOffs].Item2 - pointAy) -
                                              (pointAx - data[rangeOffs].Item1) * (avgY - pointAy)
                                         ) * 0.5;
                    if (area > maxArea)
                    {
                        maxArea = area;
                        maxAreaPoint = data[rangeOffs];
                        nextA = rangeOffs; // Next a is this b  
                    }
                }

                sampled.Add(maxAreaPoint); // Pick this point from the bucket  
                a = nextA; // This a is the next a (chosen b)  
            }

            sampled.Add(data[dataLength - 1]); // Always add last  

            return sampled;
        }

        //other implementation from:https://www.danielwjudge.com/largest-triangle-three-bucket-downsampling-c/
        public static List<Tuple<double, double>> LargestTriangleThreeBuckets (List<Tuple<double, double>> data, int threshold)
        {
            int dataLength = data.Count;
            if (threshold >= dataLength || threshold == 0)
                return data; // Nothing to do

            List<Tuple<double, double>> sampled = new List<Tuple<double, double>>(threshold);

            // Bucket size. Leave room for start and end data points
            double every = (double)(dataLength - 2) / (threshold - 2);

            int a = 0;
            Tuple<double, double> maxAreaPoint = new Tuple<double, double>(0, 0);
            int nextA = 0;

            sampled.Add(data[a]); // Always add the first point

            for (int i = 0; i < threshold - 2; i++)
            {
                // Calculate point average for next bucket (containing c)
                double avgX = 0;
                double avgY = 0;
                int avgRangeStart = (int)(Math.Floor((i + 1) * every) + 1);
                int avgRangeEnd = (int)(Math.Floor((i + 2) * every) + 1);
                avgRangeEnd = avgRangeEnd < dataLength ? avgRangeEnd : dataLength;

                int avgRangeLength = avgRangeEnd - avgRangeStart;

                for (; avgRangeStart < avgRangeEnd; avgRangeStart++)
                {
                    avgX += data[avgRangeStart].Item1; // * 1 enforces Number (value may be Date)
                    avgY += data[avgRangeStart].Item2;
                }
                avgX /= avgRangeLength;

                avgY /= avgRangeLength;

                // Get the range for this bucket
                int rangeOffs = (int)(Math.Floor((i + 0) * every) + 1);
                int rangeTo = (int)(Math.Floor((i + 1) * every) + 1);

                // Point a
                double pointAx = data[a].Item1; // enforce Number (value may be Date)
                double pointAy = data[a].Item2;

                double maxArea = -1;

                for (; rangeOffs < rangeTo; rangeOffs++)
                {
                    // Calculate triangle area over three buckets
                    double area = Math.Abs((pointAx - avgX) * (data[rangeOffs].Item2 - pointAy) -
                                           (pointAx - data[rangeOffs].Item1) * (avgY - pointAy)
                                      ) * 0.5;
                    if (area > maxArea)
                    {
                        maxArea = area;
                        maxAreaPoint = data[rangeOffs];
                        nextA = rangeOffs; // Next a is this b
                    }
                }

                sampled.Add(maxAreaPoint); // Pick this point from the bucket
                a = nextA; // This a is the next a (chosen b)
            }

            sampled.Add(data[dataLength - 1]); // Always add last

            return sampled;
        }

        //not used - needs to be tested
        //private List<Tuple<double, double>> RemoveOutliers (List<Tuple<double, double>> data)
        //{
        //    // Extract data values
        //    var dataList = new List<double>();
        //    foreach (var point in data)
        //    {
        //        dataList.Add(point.Item2);
        //    }

        //    // Calculate quartiles (Q1 and Q3) without sorting
        //    double q1 = CalculatePercentile(dataList, 0.25);
        //    double q3 = CalculatePercentile(dataList, 0.75);

        //    // Calculate interquartile range (IQR)
        //    double iqr = q3 - q1;

        //    // Define lower and upper bounds for outliers
        //    double lowerBound = q1 - 1.5 * iqr;
        //    double upperBound = q3 + 1.5 * iqr;

        //    // Filter the data, removing outliers
        //    var filteredData = new List<Tuple<double, double>>();
        //    foreach (var point in data)
        //    {
        //        if (point.Item2 >= lowerBound && point.Item2 <= upperBound)
        //        {
        //            filteredData.Add(point);
        //        }
        //    }

        //    return filteredData;
        //}

        //private double CalculatePercentile (List<double> data, double percentile)
        //{
        //    int n = data.Count;
        //    double position = (n - 1) * percentile + 1;
        //    data.Sort();
        //    double leftValue = data[(int)Math.Floor(position) - 1];
        //    double rightValue = data[(int)Math.Floor(position)];
        //    double fraction = position - Math.Floor(position);
        //    return leftValue + fraction * (rightValue - leftValue);
        //}
    }
}
