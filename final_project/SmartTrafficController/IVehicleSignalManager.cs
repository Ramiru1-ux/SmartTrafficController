namespace SmartTrafficController
{
    // Interface for managing vehicle signals across both directions of the intersection.
    public interface IVehicleSignalManager
    {
        // Returns a comma-separated status string for all vehicle signal channels.
        string GetStatus();
        // Enables or disables all vehicle signals to red.
        bool SetAllRed(bool on);
        // Enables or disables green across all vehicle signal directions.
        bool SetAllGreen(bool on);
    }
}
