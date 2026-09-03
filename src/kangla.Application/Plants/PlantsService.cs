using AutoMapper;
using kangla.Application.Images;
using kangla.Application.Plants.DTO;
using kangla.Application.Shared;
using kangla.Domain.Entities;
using kangla.Domain.Interfaces;
using kangla.Domain.Constants;

namespace kangla.Application.Plants
{
    public class PlantsService : IPlantsService
    {
        private readonly IPlantsRepository _plantsRepository;
        private readonly IWateringEventRepository _wateringEventRepository;
        private readonly IMapper _mapper;
        private readonly IImageProcessingService _imageProcessingService;
        private readonly IImageService _imageService;
        private readonly IPlantRecognitionService _plantRecognitionService;

        public PlantsService(
            IPlantsRepository plantsRepository,
            IWateringEventRepository wateringEventRepository,
            IMapper mapper,
            IImageProcessingService imageProcessingService,
            IImageService imageService,
            IPlantRecognitionService plantRecognitionService)
        {
            _plantsRepository = plantsRepository;
            _wateringEventRepository = wateringEventRepository;
            _mapper = mapper;
            _imageProcessingService = imageProcessingService;
            _imageService = imageService;
            _plantRecognitionService = plantRecognitionService;
        }

        public async Task<PagedResponseDto<PlantResponseDto>> GetPlantsAsync(string userId, int pageNumber, int pageSize, CancellationToken cancellationToken)
        {
            var plants = await _plantsRepository.GetPlantsAsync(userId, pageNumber, pageSize, cancellationToken);
            var plantResponses = _mapper.Map<PagedResponseDto<PlantResponseDto>>(plants);

            foreach (var plant in plantResponses.Data)
            {
                plant.LastWateringDateTime = await _wateringEventRepository.GetLastWateringEventDateAsync(plant.Id, cancellationToken);
            }

            return plantResponses;
        }

        public async Task<PlantResponseDto> GetPlantAsync(int plantId, string userId, CancellationToken cancellationToken)
        {
            var plant = await _plantsRepository.GetPlantByIdAsync(plantId, userId, cancellationToken) ?? throw new KeyNotFoundException($"Plant with ID {plantId} not found for current user.");
            var plantResponse = _mapper.Map<PlantResponseDto>(plant);
            plantResponse.LastWateringDateTime = await _wateringEventRepository.GetLastWateringEventDateAsync(plant.Id, cancellationToken);
            return plantResponse;
        }

        public async Task<PlantResponseDto> CreatePlantAsync(PlantCreateRequestDto plantDto, string userId, CancellationToken cancellationToken)
        {
            if (plantDto.ImageId.HasValue)
            {
                await _imageService.GetImageAsync(plantDto.ImageId.Value, userId, cancellationToken);
            }

            var plantEntity = _mapper.Map<Plant>(plantDto);
            plantEntity.UserId = userId;

            await _plantsRepository.AddPlantAsync(plantEntity, cancellationToken);

            return _mapper.Map<PlantResponseDto>(plantEntity);
        }

        public async Task<PlantResponseDto> UpdatePlantAsync(int plantId, string userId, PlantUpdateRequestDto plantDto, CancellationToken cancellationToken)
        {
            var existingEntity = await _plantsRepository.GetPlantByIdAsync(plantId, userId, cancellationToken) ?? throw new KeyNotFoundException($"Plant with id {plantId} not found for current user.");
            _mapper.Map(plantDto, existingEntity);

            //TODO manipulating image and updating plan should be done in one transaction

            //delete image if 
            if (plantDto.RemoveImage == true)
            {
                if (existingEntity.ImageId.HasValue)
                {
                    await _imageService.DeleteImageAsync(existingEntity.ImageId.Value, userId, cancellationToken);
                }
                existingEntity.ImageId = null;
            }
            else if (plantDto.Image != null && plantDto.Image.Length > 0)
            {
                
                if (!ImageConstants.AllowedContentTypes.Contains(plantDto.Image.ContentType))
                {
                    throw new ArgumentException("Only JPEG, PNG, GIF and WEBP images are allowed.");
                }

                // if image was sent with request, create new image 
                var resizedImage = await _imageProcessingService.ProcessImageAsync(plantDto.Image, 512, 512, 80, cancellationToken);
                var eTag = _imageService.GenerateETag(resizedImage);
                var newImage = new MediaImage
                {
                    Data = resizedImage,
                    ContentType = plantDto.Image.ContentType,
                    ETag = eTag
                };
                newImage = await _imageService.CreateImageAsync(newImage, userId, cancellationToken);

                //delete old image 
                if (existingEntity.ImageId.HasValue)
                {
                    await _imageService.DeleteImageAsync(existingEntity.ImageId.Value, userId, cancellationToken);
                }

                // adding new images id to wateringDevice
                if (newImage?.Id != null)
                {
                    existingEntity.ImageId = newImage.Id;
                }
            }

            await _plantsRepository.UpdatePlantAsync(existingEntity, userId, cancellationToken);

            var plantResponse = _mapper.Map<PlantResponseDto>(existingEntity);
            plantResponse.LastWateringDateTime = await _wateringEventRepository.GetLastWateringEventDateAsync(existingEntity.Id, cancellationToken);

            return plantResponse;
        }

        public async Task<bool> DeletePlantAsync(int plantId, string userId, CancellationToken cancellationToken)
        {
            var plantEntity = await _plantsRepository.GetPlantByIdAsync(plantId, userId, cancellationToken);
            if (plantEntity == null)
            {
                return false;
            }
            if (plantEntity.ImageId.HasValue)
            {
                await _imageService.DeleteImageAsync(plantEntity.ImageId.Value, userId, cancellationToken);
            }
            return await _plantsRepository.DeletePlantAsync(plantId, userId, cancellationToken);
        }

        public async Task<PlantRecognizeResponseDto> RecognizePlantAsync(PlantRecognizeRequestDto plantRecognizeDto, string userId, CancellationToken cancellationToken)
        {
            if (plantRecognizeDto.Image == null || plantRecognizeDto.Image.Length == 0)
            {
                throw new ArgumentException("No image provided");
            }

            if (!ImageConstants.AllowedContentTypes.Contains(plantRecognizeDto.Image.ContentType))
            {
                throw new ArgumentException("Only JPEG, PNG, GIF and WEBP images are allowed.");
            }

            var image = plantRecognizeDto.Image;
            var resizedImage = await _imageProcessingService.ProcessImageAsync(image, 512, 512, 80, cancellationToken);
            var eTag = _imageService.GenerateETag(resizedImage);

            var recognizedPlant = await _plantRecognitionService.RecognizePlantAsync(resizedImage, cancellationToken);

            MediaImage? newImageEntity = null;
            if (string.IsNullOrEmpty(recognizedPlant.Error) &&
                !string.Equals(recognizedPlant.IdentificationConfidence, "low", StringComparison.OrdinalIgnoreCase))
            {
                newImageEntity = await _imageService.CreateImageAsync(new MediaImage { Data = resizedImage, ContentType = image.ContentType, ETag = eTag }, userId, cancellationToken);

                if (newImageEntity == null)
                {
                    throw new InvalidOperationException("Could not save image");
                }
            }

            //Todo make better PlantRecognizeResponseDto properties
            // Return the recognized plant details or a default response for now
            return new PlantRecognizeResponseDto
            {
                CommonName = recognizedPlant.CommonName,
                LatinName = recognizedPlant.LatinName,
                Description = recognizedPlant.Description,
                WateringInstructions = recognizedPlant.WateringInstructions,
                WateringInterval = recognizedPlant.WateringInterval,
                DesiredSoilMoisturePercentage = recognizedPlant.DesiredSoilMoisturePercentage,
                ImageId = newImageEntity?.Id,
                AdditionalTips = recognizedPlant.AdditionalTips,
                IdentificationConfidence = recognizedPlant.IdentificationConfidence,
                Error = recognizedPlant.Error
            };
        }
    }
}
