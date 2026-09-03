using kangla.Application.Plants.DTO;
using kangla.Application.Shared;

namespace kangla.Application.Plants
{
    public interface IPlantsService
    {
        Task<PagedResponseDto<PlantResponseDto>> GetPlantsAsync(string userId, int pageNumber, int pageSize, CancellationToken cancellationToken);
        Task<PlantResponseDto> GetPlantAsync(int plantId, string userId, CancellationToken cancellationToken);
        Task<PlantResponseDto> CreatePlantAsync(PlantCreateRequestDto plantDto, string userId, CancellationToken cancellationToken);
        Task<PlantResponseDto> UpdatePlantAsync(int plantId, string userId, PlantUpdateRequestDto plantDto, CancellationToken cancellationToken);
        Task<bool> DeletePlantAsync(int plantId, string userId, CancellationToken cancellationToken);
        Task<PlantRecognizeResponseDto> RecognizePlantAsync(PlantRecognizeRequestDto plantRecognizeDto, string userId, CancellationToken cancellationToken);
    }
}
