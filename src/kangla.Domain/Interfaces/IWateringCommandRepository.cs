using kangla.Domain.Entities;
using kangla.Domain.Model;

namespace kangla.Domain.Interfaces
{
    public interface IWateringCommandRepository
    {
        Task<WateringCommand?> GetActiveForDeviceAsync(int deviceId, DateTime nowUtc, CancellationToken cancellationToken);
        Task<IReadOnlyCollection<WateringCommand>> GetActiveForDevicesAsync(IReadOnlyCollection<int> deviceIds, DateTime nowUtc, CancellationToken cancellationToken);
        Task<WateringCommand?> GetByIdForDeviceAsync(int commandId, int deviceId, CancellationToken cancellationToken);
        Task<WateringCommand?> GetByIdForUserAsync(int commandId, int deviceId, string userId, CancellationToken cancellationToken);
        Task<PagedResponse<WateringCommand>> GetForDeviceForUserAsync(int deviceId, string userId, int pageNumber, int pageSize, CancellationToken cancellationToken);
        Task<(WateringCommand Command, bool Created)> CreateOrGetActiveAsync(WateringCommand command, DateTime nowUtc, CancellationToken cancellationToken);
        Task UpdateAsync(WateringCommand command, CancellationToken cancellationToken);
        Task<bool> TrySetStatusAsync(int commandId, WateringCommandStatus expectedStatus, WateringCommandStatus newStatus, CancellationToken cancellationToken);
        Task<bool> TryAcknowledgeAsync(int commandId, DateTime acknowledgedAtUtc, CancellationToken cancellationToken);
        Task<bool> TryFailAsync(WateringCommand command, CancellationToken cancellationToken);
        Task<bool> TryCompleteAsync(WateringCommand command, WateringEvent wateringEvent, CancellationToken cancellationToken);
    }
}
