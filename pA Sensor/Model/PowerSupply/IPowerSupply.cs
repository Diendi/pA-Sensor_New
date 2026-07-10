using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace pA_Sensor.Model.PowerSupply
{
    /// <summary>
    /// Enum representing power supply operation types.
    /// </summary>
    public enum OperationType
    {
        LoadProfile,
        StartSequence,
        StopSequence,
        Write,
        WriteCommand,
        USB_Read,
        DisableRemote,
        // Add more as needed
    }

    /// <summary>
    /// Provides data for operation completion events.
    /// </summary>
    public class OperationCompletedEventArgs : EventArgs
    {
        /// <summary>
        /// Gets the type of the operation.
        /// </summary>
        public OperationType Operation { get; }
        /// <summary>
        /// Gets a value indicating whether the operation was successful.
        /// </summary>
        public bool Success { get; }
        /// <summary>
        /// Gets an optional message describing the operation result.
        /// </summary>
        public string Message { get; }

        public OperationCompletedEventArgs (OperationType operation, bool success, string message = null)
        {
            Operation = operation;
            Success = success;
            Message = message;
        }
    }

    /// <summary>
    /// Provides data for chart update events.
    /// </summary>
    public class ChartUpdateEventArgs : EventArgs
    {
        /// <summary>
        /// Gets the elapsed time in milliseconds.
        /// </summary>
        public double ElapsedTime { get; }
        /// <summary>
        /// Gets the voltage value.
        /// </summary>
        public double Voltage { get; }
        public ChartUpdateEventArgs (double elapsedTime, double voltage)
        {
            ElapsedTime = elapsedTime;
            Voltage = voltage;
        }
    }

    /// <summary>
    /// Provides data for list update events.
    /// </summary>
    public class ListUpdateEventArgs : EventArgs
    {
        /// <summary>
        /// Gets the string entry to be added to the list.
        /// </summary>
        public string Entry { get; }
        public ListUpdateEventArgs (string entry)
        {
            Entry = entry;
        }
    }

    /// <summary>
    /// Provides data for timer label update events.
    /// </summary>
    public class TimerLabelUpdateEventArgs : EventArgs
    {
        /// <summary>
        /// Gets the elapsed time.
        /// </summary>
        public TimeSpan Elapsed { get; }
        /// <summary>
        /// Gets the current state ("Hold" or "Ramp").
        /// </summary>
        public string State { get; }
        public TimerLabelUpdateEventArgs (TimeSpan elapsed, string state)
        {
            Elapsed = elapsed;
            State = state;
        }
    }

    /// <summary>
    /// Provides data for error events.
    /// </summary>
    public class ErrorEventArgs : EventArgs
    {
        /// <summary>
        /// Gets the exception associated with the error.
        /// </summary>
        public Exception Exception { get; }
        public ErrorEventArgs (Exception exception)
        {
            Exception = exception;
        }
    }


    /// <summary>
    /// EventArgs for the ProfileLoaded event, containing the loaded profile data.
    /// </summary>
    public class ProfileLoadedEventArgs : EventArgs
    {
        public IList<(double Voltage, double Duration, double Rampspeed)> Profile { get; }

        public ProfileLoadedEventArgs (IList<(double Voltage, double Duration, double Rampspeed)> profile)
        {
            Profile = profile;
        }
    }

    /// <summary>
    /// EventArgs for state change events, providing information about the connection and sequence status.
    /// </summary>
    public class StateChangedEventArgs : EventArgs
    {
        public bool IsConnected { get; }
        public bool IsRemoteEnabled { get; }
        public bool IsSequenceLoaded { get; }
        public bool IsSequenceRunning { get; }

        public StateChangedEventArgs (bool isConnected, bool isRemoteEnabled, bool isSequenceLoaded, bool isSequenceRunning)
        {
            IsConnected = isConnected;
            IsRemoteEnabled = isRemoteEnabled;
            IsSequenceLoaded = isSequenceLoaded;
            IsSequenceRunning = isSequenceRunning;
        }
    }

    /// <summary>
    /// Interface for a power supply model, providing control and status events for decoupled UI interaction.
    /// </summary>
    public interface IPowerSupply
    {
        /// <summary>
        /// Gets a value indicating whether the system is currently connected.
        /// </summary>
        bool IsConnected { get; set; }

        /// <summary>
        /// Gets a value indicating whether remote access is enabled.
        /// </summary>
        bool IsRemoteEnabled { get; set; }

        /// <summary>
        /// Gets a value indicating whether the sequence is loaded.
        /// </summary>
        bool IsSequenceLoaded { get; set; }

        /// <summary>
        /// Occurs when the state of the object changes.
        /// </summary>
        /// <remarks>Subscribe to this event to be notified whenever the state transitions. The <see
        /// cref="StateChangedEventArgs"/> provides details about the new state.</remarks>
        event EventHandler<StateChangedEventArgs> StateChanged;

        /// <summary>
        /// Occurs when an operation (such as start, stop, or profile load) is completed.
        /// </summary>
        event EventHandler<OperationCompletedEventArgs> OperationCompleted;

        /// <summary>
        /// Occurs when an error is encountered during any operation.
        /// </summary>
        event EventHandler<ErrorEventArgs> ErrorOccurred;

        /// <summary>
        /// Occurs when the chart data should be updated.
        /// </summary>
        event EventHandler<ChartUpdateEventArgs> ChartUpdated;

        /// <summary>
        /// Occurs when the list data should be updated.
        /// </summary>
        event EventHandler<ListUpdateEventArgs> ListUpdated;

        /// <summary>
        /// Occurs when the timer label should be updated.
        /// </summary>
        event EventHandler<TimerLabelUpdateEventArgs> TimerLabelUpdated;

        /// <summary>
        /// Occurs when a user profile has been successfully loaded.
        /// </summary>
        event EventHandler<ProfileLoadedEventArgs> ProfileLoaded;

        /// <summary>
        /// Sets the voltage setpoint.
        /// </summary>
        /// <param name="voltage">The voltage value to set.</param>
        void SendVoltage (double voltage);

        /// <summary>
        /// Starts the voltage sequence.
        /// </summary>
        void StartSequence ();

        /// <summary>
        /// Stops the voltage sequence.
        /// </summary>
        void StopSequence ();

        /// <summary>
        /// Loads a voltage profile from a file.
        /// </summary>
        /// <param name="filePath">The path to the profile file.</param>
        void LoadProfile (string filePath);

        /// <summary>
        /// Sends initialization and remote control commands to the power supply asynchronously.
        /// </summary>
        /// <returns>True if all commands were sent successfully; otherwise, false.</returns>
        Task<bool> EnableRemote ();

        /// <summary>
        /// Disables the output of the power supply.
        /// </summary>
        void DisableRemote ();

        /// <summary>
        /// Opens the power supply connection.
        /// </summary>
        void Open ();

        /// <summary>
        /// Closes the power supply connection.
        /// </summary>
        void Close ();
    }
}