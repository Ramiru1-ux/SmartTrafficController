namespace SmartTrafficController
{
    // Interface for controlling and querying the timing of traffic signal phases.
    public interface ITimeManager
    {
        // Returns a comma-separated status string for all timer devices.
        string GetStatus();
        // Waits for the specified number of seconds (phase timing).
        bool Delay(int time);
    }
}
