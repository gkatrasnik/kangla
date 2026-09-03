using kangla.Application.Shared;

namespace kangla.Application.WateringEvents
{
    public interface IWateringEventService
    {
        Task<PagedResponseDto<WateringEventResponseDto>> GetWateringEventsForPlantAsync(int plantId, string userId, int pageNumber, int pageSize, CancellationToken cancellationToken);
        Task<WateringEventResponseDto> CreateWateringEventAsync(WateringEventCreateRequestDto wateringEventDto, string userId, CancellationToken cancellationToken);
        Task<bool> DeleteWateringEventAsync(int wateringEventId, string userId, CancellationToken cancellationToken);
    }
}
