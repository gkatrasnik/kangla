using kangla.Domain.Entities;
using kangla.Domain.Interfaces;
using kangla.Domain.Model;
using Microsoft.EntityFrameworkCore;

namespace kangla.Infrastructure.Repositories
{
    public class WateringEventRepository : IWateringEventRepository
    {
        private readonly PlantsContext _context;

        public WateringEventRepository(PlantsContext context)
        {
            _context = context;
        }

        public async Task<PagedResponse<WateringEvent>> GetWateringEventsByPlantIdAsync(int plantId, string userId, int pageNumber, int pageSize, CancellationToken cancellationToken)
        {
            var totalRecords = await _context.WateringEvents.AsNoTracking()
                .Where(e => e.PlantId == plantId && e.Plant.UserId == userId)
                .CountAsync(cancellationToken);

            var wateringEvents = await _context.WateringEvents.AsNoTracking()
                                 .Where(e => e.PlantId == plantId && e.Plant.UserId == userId)
                                 .OrderByDescending(x => x.CreatedAt)
                                 .Skip((pageNumber - 1) * pageSize)
                                 .Take(pageSize)
                                 .ToListAsync(cancellationToken);

            return new PagedResponse<WateringEvent>(wateringEvents, pageNumber, pageSize, totalRecords);
        }

        public async Task AddWateringEventAsync(WateringEvent wateringEvent, CancellationToken cancellationToken)
        {
            _context.WateringEvents.Add(wateringEvent);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<int?> DeleteWateringEventAsync(int wateringEventId, string userId, CancellationToken cancellationToken)
        {
            var wateringEvent = await _context.WateringEvents
                .Include(e => e.Plant)
                .FirstOrDefaultAsync(e => e.Id == wateringEventId && e.Plant.UserId == userId, cancellationToken);
            if (wateringEvent != null)
            {
                var plantId = wateringEvent.PlantId;
                _context.WateringEvents.Remove(wateringEvent);
                await _context.SaveChangesAsync(cancellationToken);
                return plantId;
            }

            return null;
        }

        public async Task<DateTime?> GetLastWateringEventDateAsync(int plantId, CancellationToken cancellationToken)
        {
            return await _context.WateringEvents
            .Where(w => w.PlantId == plantId)
            .OrderByDescending(w => w.Start)
            .Select(w => (DateTime?)w.Start) // Cast to nullable DateTime
            .FirstOrDefaultAsync(cancellationToken);
        }
    }
}
