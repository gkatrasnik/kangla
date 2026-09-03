using kangla.Domain.Entities;
using kangla.Domain.Model;

namespace kangla.Domain.Interfaces
{
    public interface IWateringDeviceRepository
    {
        Task<PagedResponse<WateringDevice>> GetWateringDevicesAsync(string userId, int pageNumber, int pageSize, CancellationToken cancellationToken);
        Task<WateringDevice?> GetWateringDeviceByIdAsync(int deviceId, string userId, CancellationToken cancellationToken);
        Task<WateringDevice?> GetWateringDeviceByPlantIdAsync(int plantId, string userId, CancellationToken cancellationToken);
        Task<WateringDevice?> GetWateringDeviceByAccessKeyHashAsync(string accessKeyHash, CancellationToken cancellationToken);
        Task<WateringDevice?> GetUnclaimedWateringDeviceByAccessKeyHashAsync(string accessKeyHash, CancellationToken cancellationToken);
        Task ClaimWateringDeviceAsync(WateringDevice device, string userId, CancellationToken cancellationToken);
        Task UpdateWateringDeviceAsync(WateringDevice device, string userId, CancellationToken cancellationToken);
        Task<bool> DetachWateringDeviceAsync(int id, string userId, CancellationToken cancellationToken);
        Task<bool> DeleteWateringDeviceAsync(int id, string userId, CancellationToken cancellationToken);
        Task<bool> WateringDeviceExistsAsync(int deviceId, CancellationToken cancellationToken);
        Task<bool> WateringDeviceExistsForUserAsync(int deviceId, string userId, CancellationToken cancellationToken);
    }
}
