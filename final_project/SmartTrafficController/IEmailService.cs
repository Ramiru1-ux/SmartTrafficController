namespace SmartTrafficController
{
    // Interface for sending maintenance alert emails when web service logging fails.
    public interface IEmailService
    { 
        // Sends an email to the specified recipient with the given subject and message body.
        void SendMail(string to, string subject, string message);
    }
}
