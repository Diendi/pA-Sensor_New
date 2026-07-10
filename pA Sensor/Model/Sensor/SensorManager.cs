using pA_Sensor.Presenter.ConfigurationUtils;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;

namespace pA_Sensor.Model.Sensor
{

    namespace pA_Sensor.Presenter
    {
        /// <summary>
        /// Manages a collection of SensorMeasurement instances, providing thread-safe registration,
        /// unregistration, configuration, and event propagation for sensor data and configuration changes.
        /// </summary>
        public class SensorManager : ISensorManager
        {
            // Thread-safe dictionary of sensors
            private readonly ConcurrentDictionary<string, SensorMeasurement> sensors = new ConcurrentDictionary<string, SensorMeasurement>();

            // Synchronization root for thread safety
            private readonly object _syncRoot = new object();

            // Per-sensor flag to ignore measurement events during reset or until first sample after reset
            private readonly ConcurrentDictionary<string, bool> ignoreMeasurements = new ConcurrentDictionary<string, bool>();

            /// <summary>
            /// Occurs when a measurement is updated for any sensor.
            /// </summary>
            public event EventHandler<KeyAndMeasurementEventArgs> OnMeasurementUpdated;

            /// <summary>
            /// Occurs when a remote configuration is changed for any sensor.
            /// </summary>
            public event EventHandler<RemoteConfigurationChangedEventArgs> OnRemoteConfigurationChanged;

            /// <summary>
            /// Occurs when the set of sensors changes (added, removed, or updated).
            /// </summary>
            public event EventHandler<SensorsChangedEventArgs> OnSensorsChanged;

            /// <summary>
            /// Occurs when a sensor's configuration is changed by the user.
            /// </summary>
            public event EventHandler<UserInputDTO> OnSensorConfigurationChanged;

            /// <summary>
            /// Adds or replaces a SensorMeasurement with the given sensor ID.
            /// Subscribes to relevant events for the sensor.
            /// </summary>
            /// <param name="sensorId">The unique identifier for the sensor.</param>
            /// <param name="measurement">The SensorMeasurement instance to register.</param>
            public void RegisterSensor (string sensorId, SensorMeasurement measurement)
            {
                SensorMeasurement removedSensor = null;
                lock (_syncRoot)
                {
                    if (sensors.ContainsKey(sensorId))
                    {
                        removedSensor = UnregisterAndRemoveSensor(sensorId);
                    }
                    RegisterAndSubscribeSensor(sensorId, measurement);
                    ignoreMeasurements[sensorId] = false; // Ensure flag is initialized
                }
                // No need to do anything with removedSensor, just ensure events are not fired under lock
                NotifySensorsChanged();
            }

            /// <summary>
            /// Removes a sensor with the specified sensor ID, unsubscribing from its events.
            /// </summary>
            /// <param name="sensorId">The unique identifier for the sensor to remove.</param>
            public void UnregisterSensor (string sensorId)
            {
                SensorMeasurement sensor = null;
                lock (_syncRoot)
                {
                    sensor = UnregisterAndRemoveSensor(sensorId);
                }
                if (sensor != null)
                {
                    NotifySensorsChanged();
                }
            }

            /// <summary>
            /// Registers a sensor and subscribes to its events.
            /// </summary>
            /// <param name="sensorId">The unique identifier for the sensor.</param>
            /// <param name="measurement">The SensorMeasurement instance to register and subscribe.</param>
            private void RegisterAndSubscribeSensor (string sensorId, SensorMeasurement measurement)
            {
                sensors[sensorId] = measurement;

                // Subscribe to events using named handlers for safe unsubscription
                measurement.OnMeasurementUpdated += SensorMeasurement_OnMeasurementUpdated;
                measurement.OnRemoteConfigurationChanged += SensorMeasurement_OnRemoteConfigurationChanged;
                measurement.OnSensorConfigurationChanged += SensorMeasurement_OnSensorConfigurationChanged;
            }

            /// <summary>
            /// Unregisters a sensor and removes it from the dictionary.
            /// </summary>
            /// <param name="sensorId">The unique identifier for the sensor to remove.</param>
            /// <returns>The SensorMeasurement instance if it was removed; otherwise, null.</returns>
            private SensorMeasurement UnregisterAndRemoveSensor (string sensorId)
            {
                SensorMeasurement sensor;
                if (sensors.TryRemove(sensorId, out sensor))
                {
                    // Unsubscribe from events
                    sensor.OnMeasurementUpdated -= SensorMeasurement_OnMeasurementUpdated;
                    sensor.OnRemoteConfigurationChanged -= SensorMeasurement_OnRemoteConfigurationChanged;
                    sensor.OnSensorConfigurationChanged -= SensorMeasurement_OnSensorConfigurationChanged;

                    // Dispose resources if applicable
                    (sensor as IDisposable)?.Dispose();
                }

                bool _;
                ignoreMeasurements.TryRemove(sensorId, out _); // Remove ignore flag

                return sensor;
            }

            /// <summary>
            /// Removes all sensors and unsubscribes from their events.
            /// </summary>
            public void ClearSensors ()
            {
                List<string> sensorIds;
                lock (_syncRoot)
                {
                    sensorIds = new List<string>(sensors.Keys);
                    foreach (var sensorId in sensorIds)
                    {
                        UnregisterAndRemoveSensor(sensorId);
                    }
                }
                NotifySensorsChanged();
            }

            /// <summary>
            /// Applies the user input DTO to the correct sensor if it exists.
            /// </summary>
            /// <param name="dto">The user input data transfer object containing configuration changes.</param>
            public void ApplyConfiguration (UserInputDTO dto)
            {
                SensorMeasurement sensor;
                lock (_syncRoot)
                {
                    sensors.TryGetValue(dto.SensorId, out sensor);
                }
                sensor?.ApplyUserInput(dto);

                // Notify the sensor configuration change
                NotifySensorsChanged();
            }

            /// <summary>
            /// Adds current and/or voltage measurements to the specified sensor.
            /// Only one of the two lists is required.
            /// </summary>
            /// <param name="sensorId">The unique identifier for the sensor.</param>
            /// <param name="currentValues">Array of raw ADC values for current input.</param>
            /// <param name="voltageValues">Array of raw ADC values for voltage input (ignored if MeasuresVoltage is false).</param>
            public void AddMeasurements (string sensorId, ReadOnlySpan<ushort> currentValues, ReadOnlySpan<ushort> voltageValues, Guid sessionGuid, ulong? sampleCounterStart = null, uint? sampleRateHz = null)
            {
                SensorMeasurement sensor;
                lock (_syncRoot)
                {
                    sensors.TryGetValue(sensorId, out sensor);
                }

                //var timer = Stopwatch.StartNew();
                sensor?.AddMeasurements(currentValues, voltageValues, sessionGuid, sampleCounterStart, sampleRateHz);
                //timer.Stop();
                //var elapsedTime = timer.ElapsedMilliseconds;
                //Console.WriteLine($"Elapsed time for adding measurements to sensor {sensorId}: {elapsedTime} ms");

            }

            /// <summary>
            /// Gets a reference to the sensor if needed externally.
            /// </summary>
            /// <param name="sensorId">The unique identifier for the sensor.</param>
            /// <returns>The SensorMeasurement instance if found; otherwise, null.</returns>
            public SensorMeasurement GetSensor (string sensorId)
            {
                lock (_syncRoot)
                {
                    sensors.TryGetValue(sensorId, out var sensor);
                    return sensor;
                }
            }

            /// <summary>
            /// Returns all registered sensor IDs.
            /// </summary>
            /// <returns>An enumerable of all sensor IDs.</returns>
            public IEnumerable<string> GetAllSensorIds ()
            {
                lock (_syncRoot)
                {
                    // Return a snapshot to avoid enumeration issues
                    return new List<string>(sensors.Keys);
                }
            }

            /// <summary>
            /// Returns a dictionary of all registered sensors and their UserInputDTOs.
            /// </summary>
            /// <returns>A dictionary mapping sensor IDs to their UserInputDTOs.</returns>
            public Dictionary<string, UserInputDTO> GetAllSensorDTOs ()
            {
                var result = new Dictionary<string, UserInputDTO>();
                lock (_syncRoot)
                {
                    foreach (var sensorId in sensors.Keys)
                    {
                        if (sensors.TryGetValue(sensorId, out var value))
                        {
                            result.Add(sensorId, value.GetUserInputDTO());
                        }
                        else
                        {
                            throw new IndexOutOfRangeException(sensorId);
                        }
                    }
                }
                return result;
            }



            /// <summary>
            /// Disables all sensors by setting their measurement ignore flags to true.
            /// While disabled, measurement events from all sensors will be ignored and not propagated.
            /// </summary>
            /// <remarks>
            /// This method is thread-safe. It is intended to be called before toggling logging or performing
            /// operations where measurement events should be temporarily suppressed for all sensors.
            /// </remarks>
            public void DisableSensors ()
            {
                lock (_syncRoot)
                {
                    // Set the ignore flag for all currently registered sensors
                    foreach (var id in sensors.Keys)
                        ignoreMeasurements[id] = true;
                }
            }


            /// <summary>
            /// Resets all measurements and time tracking for all sensors.
            /// Sets ignoreMeasurements to true for all sensors at the start,
            /// and to false for each sensor when a measurement with NewTimes[0] == 0 is received,
            /// or for all at the end of the reset.
            /// </summary>
            public void ResetSensors (Guid sessionGuid)
            {
                List<string> sensorIds;
                List<SensorMeasurement> sensorList;
                lock (_syncRoot)
                {
                    sensorIds = new List<string>(sensors.Keys);
                    sensorList = new List<SensorMeasurement>(sensors.Values);
                    // Set ignore flag for all sensors before reset
                    foreach (var id in sensorIds)
                        ignoreMeasurements[id] = true;
                }
                // Call RestartMeasurement on each sensor
                foreach (var sensor in sensorList)
                {
                    sensor?.RestartMeasurement(sessionGuid);
                }
                // Clear ignore flag for all sensors after reset (is also reset when a measurement with time == 0 is fired)
                foreach (var id in sensorIds)
                {
                    ignoreMeasurements[id] = false;
                }
            }

            /// <summary>
            /// Adds a new sensor to the list or updates the measurement count if it already exists.
            /// Removes sensors that are not present in the passed dictionary.
            /// </summary>
            /// <param name="sensorIdToMeasurementCountMap">A dictionary mapping sensor IDs to their respective measurement counts.</param>
            public void UpdateSensorList (Dictionary<string, int> sensorIdToMeasurementCountMap)
            {
                List<string> sensorsToRemove;
                List<KeyValuePair<string, int>> sensorsToAddOrUpdate;
                lock (_syncRoot)
                {
                    // Remove sensors not in the new list
                    sensorsToRemove = new List<string>();
                    foreach (var existingSensorId in sensors.Keys)
                    {
                        if (!sensorIdToMeasurementCountMap.ContainsKey(existingSensorId))
                        {
                            sensorsToRemove.Add(existingSensorId);
                        }
                    }
                    foreach (var sensorId in sensorsToRemove)
                    {
                        UnregisterAndRemoveSensor(sensorId);
                    }

                    // Prepare add or update sensors
                    sensorsToAddOrUpdate = new List<KeyValuePair<string, int>>(sensorIdToMeasurementCountMap);
                }

                // Add or update sensors outside the lock to avoid holding the lock during construction/event subscription
                foreach (var kvp in sensorsToAddOrUpdate)
                {
                    var sensorId = kvp.Key;
                    var numberOfMeasurements = kvp.Value;
                    bool needsAdd = false;
                    SensorMeasurement sensor = null;

                    lock (_syncRoot)
                    {
                        if (sensors.TryGetValue(sensorId, out sensor))
                        {
                            // Update measurement count
                        }
                        else
                        {
                            needsAdd = true;
                        }
                    }

                    if (sensor != null)
                    {
                        sensor.UpdateMeasurementCount(numberOfMeasurements);
                    }
                    else if (needsAdd)
                    {
                        var sensorConfig = new SensorConfiguration();

                        var newSensor = new SensorMeasurement(sensorId, sensorConfig, numberOfMeasurements);
                        lock (_syncRoot)
                        {
                            RegisterAndSubscribeSensor(sensorId, newSensor);
                            ignoreMeasurements[sensorId] = false;
                        }

                        // Update the Samplingrate on the sensor to the default value
                        OnRemoteConfigurationChanged?.Invoke(sensorConfig, new RemoteConfigurationChangedEventArgs(false, false)
                        {
                            SensorId = sensorId,
                            SamplingRateChanged = true,
                            NewSamplingRate = sensorConfig.SamplingRateHz
                        });
                    }
                }

                NotifySensorsChanged();
            }

            /// <summary>
            /// Notifies listeners that the set of sensors has changed.
            /// </summary>
            private void NotifySensorsChanged ()
            {
                Dictionary<string, UserInputDTO> sensorDictionary;
                lock (_syncRoot)
                {
                    sensorDictionary = new Dictionary<string, UserInputDTO>();
                    foreach (var sensor in sensors)
                    {
                        var dto = sensor.Value.GetUserInputDTO();
                        dto.SensorId = sensor.Key;
                        sensorDictionary.Add(sensor.Key, dto);
                    }
                }
                var handler = OnSensorsChanged;
                if (handler != null)
                    handler(this, new SensorsChangedEventArgs(sensorDictionary));
            }

            /// <summary>
            /// Handles the OnMeasurementUpdated event for a sensor.
            /// Only propagates the event if ignoreMeasurements is false for the sensor.
            /// If a measurement with NewTimes[0] == 0 is received, clears the ignore flag for that sensor.
            /// </summary>
            /// <param name="sender">The sensor that fired the event.</param>
            /// <param name="e">The measurement event arguments.</param>
            private void SensorMeasurement_OnMeasurementUpdated (object sender, MeasurementEventArgs e)
            {
                string sensorId = null;
                // Only hold lock for dictionary lookup, not for event invocation
                lock (_syncRoot)
                {
                    foreach (var kvp in sensors)
                    {
                        if (ReferenceEquals(kvp.Value, sender))
                        {
                            sensorId = kvp.Key;
                            break;
                        }
                    }
                }
                if (sensorId != null)
                {
                    bool ignore = false;
                    ignoreMeasurements.TryGetValue(sensorId, out ignore);
                    if (ignore)
                    {
                        // If LogData.Time[0] == 0, clear the flag and allow propagation (this means the measurement was restarted successfully)
                        if (e.LogData.Time != null && e.LogData.Time.Length > 0 && e.LogData.Time[0] == 0)
                        {
                            ignoreMeasurements[sensorId] = false;
                        }
                        else
                        {
                            // Ignore this measurement
                            return;
                        }
                    }
                    // Copy handler outside lock to avoid deadlocks
                    var handler = OnMeasurementUpdated;
                    if (handler != null)
                        handler(this, new KeyAndMeasurementEventArgs(sensorId, e));
                }
            }

            /// <summary>
            /// Handles the OnRemoteConfigurationChanged event for a sensor.
            /// Ensures the event args always have the correct sensorId.
            /// </summary>
            /// <param name="sender">The sensor that fired the event.</param>
            /// <param name="e">The remote configuration event arguments.</param>
            private void SensorMeasurement_OnRemoteConfigurationChanged (object sender, RemoteConfigurationChangedEventArgs e)
            {
                string sensorId = null;
                lock (_syncRoot)
                {
                    foreach (var kvp in sensors)
                    {
                        if (ReferenceEquals(kvp.Value, sender))
                        {
                            sensorId = kvp.Key;
                            // Set the sensorId in the event args if possible
                            var prop = e.GetType().GetProperty("SensorId");
                            if (prop != null && prop.CanWrite)
                            {
                                prop.SetValue(e, sensorId, null);
                            }
                            break;
                        }
                    }
                }

                if ((bool)e.GetType().GetProperty("SamplingRateChanged")?.GetValue(e, null))
                {
                    var newSamplingRate = (double)e.GetType().GetProperty("NewSamplingRate")?.GetValue(e, null);
                    updateSamplingRates(sensorId, newSamplingRate);
                }
                var handler = OnRemoteConfigurationChanged;
                if (handler != null)
                    handler(this, e);
            }

            /// <summary>
            /// Handles the OnSensorConfigurationChanged event for a sensor.
            /// </summary>
            /// <param name="sender">The sensor that fired the event.</param>
            /// <param name="args">The user input DTO containing configuration changes.</param>
            private void SensorMeasurement_OnSensorConfigurationChanged (object sender, UserInputDTO args)
            {
                string sensorId = null;
                lock (_syncRoot)
                {
                    foreach (var kvp in sensors)
                    {
                        if (ReferenceEquals(kvp.Value, sender))
                        {
                            sensorId = kvp.Key;
                            args.SensorId = sensorId;
                            break;
                        }
                    }
                }
                var handler = OnSensorConfigurationChanged;
                if (handler != null)
                    handler(this, args);
            }

            /// <summary>
            /// Propagates the new sampling rate to all sensors except the one with the given sensorId.
            /// </summary>
            /// <param name="sensorId">The sensor ID to exclude from the update.</param>
            /// <param name="newSamplingRate">New sampling rate for all sensors.</param>
            private void updateSamplingRates (string sensorId, double newSamplingRate)
            {
                // ---This method is currently not used, but can be MODIFIED if needed in the future.---

                //List<KeyValuePair<string, SensorMeasurement>> sensorList;
                //lock (_syncRoot)
                //{
                //    sensorList = new List<KeyValuePair<string, SensorMeasurement>>(sensors);
                //}
                //foreach (var kvp in sensorList)
                //{
                //    if (kvp.Key == sensorId)
                //        continue; // Skip the sensor with the given id

                //    var sensor = kvp.Value;
                //    if (sensor != null)
                //    {
                //        var dto = sensor.GetUserInputDTO();
                //        double oldSamplingRate = 0;
                //        if (!string.IsNullOrEmpty(dto.SamplingRate) && ConfigurationMapper.SamplingRateOptions.ContainsKey(dto.SamplingRate))
                //            oldSamplingRate = ConfigurationMapper.SamplingRateOptions[dto.SamplingRate];
                //        if (newSamplingRate != oldSamplingRate)
                //        {
                //            // Find the display string for the new sampling rate
                //            string newSamplingRateStr = ConfigurationMapper.SamplingRateOptions.FirstOrDefault(x => x.Value == newSamplingRate).Key;
                //            if (!string.IsNullOrEmpty(newSamplingRateStr))
                //                dto.SamplingRate = newSamplingRateStr;
                //            sensor.ApplyUserInput(dto);
                //        }
                //    }
                //}
            }

            /// <summary>
            /// Sets the session GUID for all sensors.
            /// </summary>
            /// <param name="sessionGuid">The session GUID to set for all sensors.</param>
            public void SetAllSensorsSessionGuid (Guid sessionGuid)
            {
                lock (_syncRoot)
                {
                    foreach (var sensor in sensors.Values)
                    {
                        sensor.SetSessionGuid(sessionGuid);
                    }
                }
            }

            public bool AllSensorsNulled ()
            {
                bool result = true;
                lock (_syncRoot)
                {
                    foreach (var sensor in sensors.Values)
                    {
                        if (!sensor.IsNulled)
                        {
                            result = false;
                            break;
                        }
                    }
                }
                return result;
            }

            public void UpdateSensorStatus (string sensorId, Guid sessionGuid, int? frequency = null, int? pgaGain = null, bool sync = false)
            {
                lock (_syncRoot)
                {
                    if (sensors.TryGetValue(sensorId, out var sensor))
                    {
                        sensor.UpdateSensorStatus(sessionGuid, frequency, pgaGain, sync);
                    }
                }
            }
        }
    }
}
