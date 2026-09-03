using kangla.Application.Shared;

namespace kangla.Application.WateringDevices
{
    public interface IWateringDeviceService
    {
        Task<PagedResponseDto<WateringDeviceResponseDto>> GetWateringDevicesAsync(string userId, int pageNumber, int pageSize, CancellationToken cancellationToken);
        Task<WateringDeviceResponseDto> GetWateringDeviceAsync(int deviceId, string userId, CancellationToken cancellationToken);
        Task<WateringDeviceResponseDto?> GetWateringDeviceByPlantIdAsync(int plantId, string userId, CancellationToken cancellationToken);
        Task<WateringDeviceResponseDto> ClaimWateringDeviceAsync(WateringDeviceCreateRequestDto wateringDevice, string userId, CancellationToken cancellationToken);
        Task<WateringDeviceResponseDto> UpdateWateringDeviceAsync(int deviceId, string userId, WateringDeviceUpdateRequestDto wateringDevice, CancellationToken cancellationToken);
        Task<bool> DetachWateringDeviceAsync(int deviceId, string userId, CancellationToken cancellationToken);
        Task<bool> DeleteWateringDeviceAsync(int deviceId, string userId, CancellationToken cancellationToken);
    }
}
