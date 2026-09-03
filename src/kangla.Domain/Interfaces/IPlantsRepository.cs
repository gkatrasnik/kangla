using kangla.Domain.Entities;
using kangla.Domain.Model;

namespace kangla.Domain.Interfaces
{
    public interface IPlantsRepository
    {
        Task<PagedResponse<Plant>> GetPlantsAsync(string userId, int pageNumber, int pageSize, CancellationToken cancellationToken);
        Task<Plant?> GetPlantByIdAsync(int plantId, string userId, CancellationToken cancellationToken);
        Task AddPlantAsync(Plant plant, CancellationToken cancellationToken);
        Task UpdatePlantAsync(Plant plant, string userId, CancellationToken cancellationToken);
        Task<bool> DeletePlantAsync(int plantId, string userId, CancellationToken cancellationToken);
        Task<bool> PlantExistsAsync(int plantId, CancellationToken cancellationToken);
        Task<bool> PlantExistsForUserAsync(int plantId, string userId, CancellationToken cancellationToken);
    }
}
