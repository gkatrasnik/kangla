using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using System.Security.Claims;
using kangla.Application.WateringEvents;
using kangla.Application.Shared;

namespace kangla.WebApi.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class WateringEventsController : ControllerBase
    {
        private readonly IWateringEventService _wateringEventService;

        public WateringEventsController(IWateringEventService wateringEventService)
        {
            _wateringEventService = wateringEventService;
        }

        [Authorize]
        [HttpGet("plant/{plantId}")]
        public async Task<ActionResult<PagedResponseDto<WateringEventResponseDto>>> GetWateringEventsForPlant(int plantId, CancellationToken cancellationToken, int pageNumber = 1, int pageSize = 10)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException("User ID could not be retrieved from the token.");

            if (pageNumber < 1 || pageSize < 1)
            {
                throw new ArgumentException("Page number and page size must be greater than 0.");
            }
            var wateringEvents = await _wateringEventService.GetWateringEventsForPlantAsync(plantId, userId, pageNumber, pageSize, cancellationToken);
            return Ok(wateringEvents);
        }

        [Authorize]
        [HttpPost]
        public async Task<ActionResult<WateringEventResponseDto>> PostWateringEvent(WateringEventCreateRequestDto wateringEvent, CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException("User ID could not be retrieved from the token.");
            var createdEvent = await _wateringEventService.CreateWateringEventAsync(wateringEvent, userId, cancellationToken);
            return CreatedAtAction(nameof(GetWateringEventsForPlant), new { plantId = createdEvent.PlantId }, createdEvent);
        }

        [Authorize]
        [HttpDelete("{wateringEventId}")]
        public async Task<IActionResult> DeletePlant(int wateringEventId, CancellationToken cancellationToken)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier) ?? throw new UnauthorizedAccessException("User ID could not be retrieved from the token.");
            var deleted = await _wateringEventService.DeleteWateringEventAsync(wateringEventId, userId, cancellationToken);
            if (!deleted)
            {
                return NotFound(new { message = $"Watering event with ID {wateringEventId} not found." });
            }

            return NoContent();
        }
    }
}
