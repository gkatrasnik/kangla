using kangla.Domain.Entities;
using kangla.Domain.Interfaces;
using kangla.Domain.Model;
using Microsoft.EntityFrameworkCore;

namespace kangla.Infrastructure.Repositories
{
    public class PlantsRepository : IPlantsRepository
    {
        private readonly PlantsContext _context;

        public PlantsRepository(PlantsContext context)
        {
            _context = context;
        }

        public async Task<PagedResponse<Plant>> GetPlantsAsync(string userId, int pageNumber, int pageSize, CancellationToken cancellationToken)
        {
            var totalRecords = await _context.Plants.AsNoTracking()
                .Where(w => w.UserId == userId)
                .CountAsync(cancellationToken);

            var plants = await _context.Plants.AsNoTracking()
                .Where(w => w.UserId == userId)
                .OrderByDescending(x => x.CreatedAt)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResponse<Plant>(plants, pageNumber, pageSize, totalRecords);
        }

        public async Task<Plant?> GetPlantByIdAsync(int plantId, string userId, CancellationToken cancellationToken)
        {
            return await _context.Plants.AsNoTracking()
                .Where(d => d.Id == plantId && d.UserId == userId)
                .FirstOrDefaultAsync(cancellationToken);
        }

        public async Task AddPlantAsync(Plant plant, CancellationToken cancellationToken)
        {
            _context.Plants.Add(plant);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task UpdatePlantAsync(Plant plant, string userId, CancellationToken cancellationToken)
        {
            if (plant == null)
            {
                throw new ArgumentNullException(nameof(plant));
            }

            var existingPlant = await _context.Plants
                .FirstOrDefaultAsync(d => d.Id == plant.Id && d.UserId == userId, cancellationToken);

            if (existingPlant == null)
            {
                throw new InvalidOperationException($"Plant with Id {plant.Id} does not exist for current user.");
            }

            _context.Entry(existingPlant).CurrentValues.SetValues(plant);

            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> DeletePlantAsync(int plantId, string userId, CancellationToken cancellationToken)
        {
            var plant = await _context.Plants
                .FirstOrDefaultAsync(p => p.Id == plantId && p.UserId == userId, cancellationToken);
            if (plant != null)
            {
                _context.Plants.Remove(plant);
                await _context.SaveChangesAsync(cancellationToken);
                return true;
            }

            return false;
        }

        public async Task<bool> PlantExistsAsync(int plantId, CancellationToken cancellationToken)
        {
            return await _context.Plants.AnyAsync(e => e.Id == plantId, cancellationToken);
        }

        public async Task<bool> PlantExistsForUserAsync(int plantId, string userId, CancellationToken cancellationToken)
        {
            return await _context.Plants.AnyAsync(e => e.Id == plantId && e.UserId == userId, cancellationToken);
        }
    }
}
