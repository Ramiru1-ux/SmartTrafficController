namespace SmartTrafficController
{
    // Interface for logging signal state events and faults to a remote web service.
    public interface IWebService
    {
        // Logs that an engineer is required, with a description of the fault type(s).
        void LogEngineerRequired(string type);
        // Signals that a fault has been detected in the system.
        bool FaultDetected(bool on);
    }
}
