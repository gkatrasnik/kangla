using kangla.Domain.Entities;
using kangla.Domain.Interfaces;
using kangla.Domain.Model;
using Microsoft.EntityFrameworkCore;

namespace kangla.Infrastructure.Repositories
{
    public class WateringCommandRepository : IWateringCommandRepository
    {
        private readonly PlantsContext _context;

        public WateringCommandRepository(PlantsContext context)
        {
            _context = context;
        }

        public async Task<WateringCommand?> GetActiveForDeviceAsync(int deviceId, DateTime nowUtc, CancellationToken cancellationToken)
        {
            var activeCommands = await GetActiveForDevicesAsync(new[] { deviceId }, nowUtc, cancellationToken);
            return activeCommands.FirstOrDefault();
        }

        public async Task<IReadOnlyCollection<WateringCommand>> GetActiveForDevicesAsync(
            IReadOnlyCollection<int> deviceIds,
            DateTime nowUtc,
            CancellationToken cancellationToken)
        {
            if (deviceIds.Count == 0)
            {
                return Array.Empty<WateringCommand>();
            }

            var distinctDeviceIds = deviceIds.Distinct().ToArray();
            var candidates = await _context.WateringCommands
                .AsNoTracking()
                .Where(c => distinctDeviceIds.Contains(c.WateringDeviceId)
                    && (c.Status == WateringCommandStatus.Pending || c.Status == WateringCommandStatus.Acknowledged))
                .ToListAsync(cancellationToken);

            var expiredCommandIds = candidates
                .Where(c => c.Status == WateringCommandStatus.Pending && c.ExpiresAtUtc <= nowUtc)
                .Select(c => c.Id)
                .ToArray();
            if (expiredCommandIds.Length > 0)
            {
                await _context.WateringCommands
                    .Where(c => expiredCommandIds.Contains(c.Id) && c.Status == WateringCommandStatus.Pending)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.Status, WateringCommandStatus.Expired), cancellationToken);
            }

            var timedOutCommandIds = candidates
                .Where(c => c.Status == WateringCommandStatus.Acknowledged && HasAcknowledgementTimedOut(c, nowUtc))
                .Select(c => c.Id)
                .ToArray();
            if (timedOutCommandIds.Length > 0)
            {
                await _context.WateringCommands
                    .Where(c => timedOutCommandIds.Contains(c.Id) && c.Status == WateringCommandStatus.Acknowledged)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.Status, WateringCommandStatus.TimedOut), cancellationToken);
            }

            return await _context.WateringCommands
                .AsNoTracking()
                .Where(c => distinctDeviceIds.Contains(c.WateringDeviceId)
                    && (c.Status == WateringCommandStatus.Pending || c.Status == WateringCommandStatus.Acknowledged))
                .OrderBy(c => c.WateringDeviceId)
                .ThenBy(c => c.RequestedAtUtc)
                .ToListAsync(cancellationToken);
        }

        public async Task<WateringCommand?> GetByIdForDeviceAsync(int commandId, int deviceId, CancellationToken cancellationToken)
        {
            return await _context.WateringCommands
                .AsNoTracking()
                .Include(c => c.WateringDevice)
                .FirstOrDefaultAsync(c => c.Id == commandId && c.WateringDeviceId == deviceId, cancellationToken);
        }

        public async Task<WateringCommand?> GetByIdForUserAsync(int commandId, int deviceId, string userId, CancellationToken cancellationToken)
        {
            return await _context.WateringCommands
                .AsNoTracking()
                .Include(c => c.WateringDevice)
                .FirstOrDefaultAsync(c => c.Id == commandId && c.WateringDeviceId == deviceId && c.WateringDevice.UserId == userId, cancellationToken);
        }

        public async Task<PagedResponse<WateringCommand>> GetForDeviceForUserAsync(int deviceId, string userId, int pageNumber, int pageSize, CancellationToken cancellationToken)
        {
            var commands = _context.WateringCommands.AsNoTracking()
                .Where(c => c.WateringDeviceId == deviceId && c.WateringDevice.UserId == userId);

            var totalRecords = await commands.CountAsync(cancellationToken);
            var page = await commands
                .OrderByDescending(c => c.RequestedAtUtc)
                .Skip((pageNumber - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new PagedResponse<WateringCommand>(page, pageNumber, pageSize, totalRecords);
        }

        public async Task<(WateringCommand Command, bool Created)> CreateOrGetActiveAsync(WateringCommand command, DateTime nowUtc, CancellationToken cancellationToken)
        {
            _context.WateringCommands.Add(command);
            try
            {
                await _context.SaveChangesAsync(cancellationToken);
                return (command, true);
            }
            catch (DbUpdateException)
            {
                _context.Entry(command).State = EntityState.Detached;
                var activeCommand = await GetActiveForDeviceAsync(command.WateringDeviceId, nowUtc, cancellationToken);
                if (activeCommand is null)
                {
                    throw;
                }

                return (activeCommand, false);
            }
        }

        public async Task UpdateAsync(WateringCommand command, CancellationToken cancellationToken)
        {
            var existingCommand = await _context.WateringCommands.FirstOrDefaultAsync(c => c.Id == command.Id, cancellationToken)
                ?? throw new KeyNotFoundException($"Watering command with ID {command.Id} was not found.");

            _context.Entry(existingCommand).CurrentValues.SetValues(command);
            await _context.SaveChangesAsync(cancellationToken);
        }

        public async Task<bool> TrySetStatusAsync(int commandId, WateringCommandStatus expectedStatus, WateringCommandStatus newStatus, CancellationToken cancellationToken)
        {
            var affectedRows = await _context.WateringCommands
                .Where(c => c.Id == commandId && c.Status == expectedStatus)
                .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.Status, newStatus), cancellationToken);

            return affectedRows == 1;
        }

        public async Task<bool> TryAcknowledgeAsync(int commandId, DateTime acknowledgedAtUtc, CancellationToken cancellationToken)
        {
            var affectedRows = await _context.WateringCommands
                .Where(c => c.Id == commandId && c.Status == WateringCommandStatus.Pending)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(c => c.Status, WateringCommandStatus.Acknowledged)
                    .SetProperty(c => c.AcknowledgedAtUtc, acknowledgedAtUtc), cancellationToken);

            return affectedRows == 1;
        }

        public async Task<bool> TryFailAsync(WateringCommand command, CancellationToken cancellationToken)
        {
            var affectedRows = await _context.WateringCommands
                .Where(c => c.Id == command.Id
                    && (c.Status == WateringCommandStatus.Acknowledged || c.Status == WateringCommandStatus.TimedOut))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(c => c.Status, WateringCommandStatus.Failed)
                    .SetProperty(c => c.StartedAtUtc, command.StartedAtUtc)
                    .SetProperty(c => c.FinishedAtUtc, command.FinishedAtUtc)
                    .SetProperty(c => c.FailureReason, command.FailureReason), cancellationToken);

            return affectedRows == 1;
        }

        public async Task<bool> TryCompleteAsync(WateringCommand command, WateringEvent wateringEvent, CancellationToken cancellationToken)
        {
            await using var transaction = await _context.Database.BeginTransactionAsync(cancellationToken);
            _context.WateringEvents.Add(wateringEvent);
            await _context.SaveChangesAsync(cancellationToken);

            var affectedRows = await _context.WateringCommands
                .Where(c => c.Id == command.Id
                    && (c.Status == WateringCommandStatus.Acknowledged || c.Status == WateringCommandStatus.TimedOut))
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(c => c.Status, WateringCommandStatus.Completed)
                    .SetProperty(c => c.StartedAtUtc, command.StartedAtUtc)
                    .SetProperty(c => c.FinishedAtUtc, command.FinishedAtUtc)
                    .SetProperty(c => c.FailureReason, (string?)null)
                    .SetProperty(c => c.WateringEventId, wateringEvent.Id), cancellationToken);

            if (affectedRows != 1)
            {
                await transaction.RollbackAsync(cancellationToken);
                _context.Entry(wateringEvent).State = EntityState.Detached;
                return false;
            }

            await transaction.CommitAsync(cancellationToken);
            command.WateringEventId = wateringEvent.Id;
            return true;
        }

        private static bool HasAcknowledgementTimedOut(WateringCommand command, DateTime nowUtc)
        {
            return command.AcknowledgedAtUtc.HasValue
                && command.AcknowledgedAtUtc.Value.AddSeconds(command.DurationSeconds).AddMinutes(2) <= nowUtc;
        }
    }
}
