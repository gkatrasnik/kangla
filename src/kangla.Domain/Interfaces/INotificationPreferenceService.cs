namespace kangla.Domain.Interfaces
{
    public interface INotificationPreferenceService
    {
        Task<bool> GetWateringReminderEmailsEnabledAsync(string userId, CancellationToken cancellationToken);
        Task<bool> SetWateringReminderEmailsEnabledAsync(string userId, bool enabled, CancellationToken cancellationToken);
    }
}
