namespace LegacyRenewalApp
{
    public interface INotificationService
    {
        void SendEmail(string email, string subject, string body);
    }
}