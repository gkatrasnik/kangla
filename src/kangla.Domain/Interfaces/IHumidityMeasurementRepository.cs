using kangla.Domain.Entities;
using kangla.Domain.Model;

namespace kangla.Domain.Interfaces
{
    public interface IHumidityMeasurementRepository
    {
        Task<PagedResponse<HumidityMeasurement>> GetHumidityMeasurementsByDeviceIdAsync(int deviceId, string userId, int pageNumber, int pageSize, CancellationToken cancellationToken);
        Task<IReadOnlyDictionary<int, HumidityMeasurement>> GetLatestHumidityMeasurementsByDeviceIdsAsync(IReadOnlyCollection<int> deviceIds, CancellationToken cancellationToken);
        Task AddHumidityMeasurementAsync(HumidityMeasurement humidityMeasurement, CancellationToken cancellationToken);
    }
}
