using kangla.Domain.Entities;
using kangla.Domain.Model;

namespace kangla.Domain.Interfaces
{
    public interface IWateringEventRepository
    {
        Task<PagedResponse<WateringEvent>> GetWateringEventsByPlantIdAsync(int plantId, string userId, int pageNumber, int pageSize, CancellationToken cancellationToken);
        Task AddWateringEventAsync(WateringEvent wateringEvent, CancellationToken cancellationToken);
        Task<int?> DeleteWateringEventAsync(int wateringEventId, string userId, CancellationToken cancellationToken);
        Task<DateTime?> GetLastWateringEventDateAsync(int plantId, CancellationToken cancellationToken);
    }
}
