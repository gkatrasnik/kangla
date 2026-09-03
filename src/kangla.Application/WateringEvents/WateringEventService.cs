using AutoMapper;
using kangla.Application.ClientUpdates;
using kangla.Application.Shared;
using kangla.Domain.Entities;
using kangla.Domain.Interfaces;

namespace kangla.Application.WateringEvents
{
    public class WateringEventService : IWateringEventService
    {
        private readonly IWateringEventRepository _wateringEventRepository;
        private readonly IPlantsRepository _plantsRepository;
        private readonly IMapper _mapper;
        private readonly IClientStateChangeNotifier _clientStateChangeNotifier;
        private readonly TimeProvider _timeProvider;

        public WateringEventService(
            IWateringEventRepository wateringEventRepository,
            IPlantsRepository plantsRepository,
            IMapper mapper,
            IClientStateChangeNotifier clientStateChangeNotifier,
            TimeProvider timeProvider)
        {
            _wateringEventRepository = wateringEventRepository;
            _plantsRepository = plantsRepository;
            _mapper = mapper;
            _clientStateChangeNotifier = clientStateChangeNotifier;
            _timeProvider = timeProvider;
        }

        public async Task<PagedResponseDto<WateringEventResponseDto>> GetWateringEventsForPlantAsync(int plantId, string userId, int pageNumber, int pageSize, CancellationToken cancellationToken)
        {
            var plantExists = await _plantsRepository.PlantExistsForUserAsync(plantId, userId, cancellationToken);
            if (!plantExists)
            {
                throw new ArgumentException($"Plant with ID {plantId} does not exist, or does not belong to current user.");
            }

            var wateringEvents = await _wateringEventRepository.GetWateringEventsByPlantIdAsync(plantId, userId, pageNumber, pageSize, cancellationToken);

            return _mapper.Map<PagedResponseDto<WateringEventResponseDto>>(wateringEvents);
        }

        public async Task<WateringEventResponseDto> CreateWateringEventAsync(WateringEventCreateRequestDto wateringEventDto, string userId, CancellationToken cancellationToken)
        {
            var plantExists = await _plantsRepository.PlantExistsForUserAsync(wateringEventDto.PlantId, userId, cancellationToken);
            if (!plantExists)
            {
                throw new KeyNotFoundException($"Plant with ID {wateringEventDto.PlantId} was not found.");
            }

            var entity = _mapper.Map<WateringEvent>(wateringEventDto);
            await _wateringEventRepository.AddWateringEventAsync(entity, cancellationToken);
            await NotifyPlantWateringChangedAsync(userId, entity.PlantId, cancellationToken);

            return _mapper.Map<WateringEventResponseDto>(entity);
        }

        public async Task<bool> DeleteWateringEventAsync(int wateringEventId, string userId, CancellationToken cancellationToken)
        {
            var plantId = await _wateringEventRepository.DeleteWateringEventAsync(wateringEventId, userId, cancellationToken);
            if (!plantId.HasValue)
            {
                return false;
            }

            await NotifyPlantWateringChangedAsync(userId, plantId.Value, cancellationToken);
            return true;
        }

        private Task NotifyPlantWateringChangedAsync(string userId, int plantId, CancellationToken cancellationToken)
        {
            return _clientStateChangeNotifier.NotifyAsync(userId, new ClientStateChangedDto
            {
                PlantId = plantId,
                Resources = new[] { ClientStateResource.Plant, ClientStateResource.WateringEvents },
                OccurredAtUtc = _timeProvider.GetUtcNow().UtcDateTime
            }, cancellationToken);
        }
    }
}
