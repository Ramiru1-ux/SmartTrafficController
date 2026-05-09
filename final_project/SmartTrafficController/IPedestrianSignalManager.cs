namespace SmartTrafficController
{
    // Interface for managing the pedestrian crossing signals (wait/walk).
    public interface IPedestrianSignalManager
    {
        // Returns a comma separated status string for all pedestrian signal devices.
        string GetStatus();
        // Enables or disables the pedestrian walk signal.
        bool SetWalk(bool on);
        // Enables or disables the pedestrian wait signal.
        bool SetWait(bool on);
        // Enables or disables the audible pedestrian crossing indicator.
        bool SetAudible(bool on);
    }
}
