using pA_Sensor.Presenter.ConfigurationUtils;
using System;
using System.Collections.Generic;

namespace pA_Sensor.Model.Sensor
{
    public interface ISensorManager
    {
        void AddMeasurements (string sensorId, ReadOnlySpan<ushort> currentValues, ReadOnlySpan<ushort> voltageValues, Guid sessionGuid, ulong? sampleCounterStart = null, uint? sampleRateHz = null);
        void ApplyConfiguration (UserInputDTO dto);
        IEnumerable<string> GetAllSensorIds ();
        SensorMeasurement GetSensor (string sensorId);
        Dictionary<string, UserInputDTO> GetAllSensorDTOs ();
        //TODO: Check if this has to be public
        void RegisterSensor (string sensorId, SensorMeasurement measurement);
        //TODO: Check if this has to be public
        void UnregisterSensor (string sensorId);
        //TODO: Check if this has to be public
        void ClearSensors ();
        void DisableSensors ();
        void ResetSensors (Guid sessionGuid);
        void SetAllSensorsSessionGuid (Guid sessionGuid);
        bool AllSensorsNulled ();
        void UpdateSensorList (Dictionary<string, int> sensorIdToMeasurementCountMap);
        void UpdateSensorStatus (string sensorId, Guid sessionGuid, int? frequency = null, int? pgaGain = null, bool sync = false);

        event EventHandler<KeyAndMeasurementEventArgs> OnMeasurementUpdated;
        event EventHandler<RemoteConfigurationChangedEventArgs> OnRemoteConfigurationChanged;
        event EventHandler<SensorsChangedEventArgs> OnSensorsChanged;
        event EventHandler<UserInputDTO> OnSensorConfigurationChanged;
    }
    public class SensorsChangedEventArgs : EventArgs
    {
        public Dictionary<string, UserInputDTO> Sensors;
        public SensorsChangedEventArgs (Dictionary<string, UserInputDTO> sensors)
        {
            Sensors = sensors;
        }
    }
    public class KeyAndMeasurementEventArgs : EventArgs
    {
        public string SensorId;

        public MeasurementEventArgs Measurements;

        public KeyAndMeasurementEventArgs (string sensorId, MeasurementEventArgs measurements)
        {
            SensorId = sensorId;
            Measurements = measurements;
        }
    }

}
