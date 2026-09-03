using kangla.Application.Shared;

namespace kangla.Application.WateringCommands
{
    public interface IWateringCommandService
    {
        Task<(WateringCommandResponseDto Command, bool Created)> CreateForUserAsync(int deviceId, string userId, CancellationToken cancellationToken);
        Task<WateringCommandResponseDto> GetForUserAsync(int deviceId, int commandId, string userId, CancellationToken cancellationToken);
        Task<PagedResponseDto<WateringCommandResponseDto>> GetForDeviceForUserAsync(int deviceId, string userId, int pageNumber, int pageSize, CancellationToken cancellationToken);
        Task CancelForUserAsync(int deviceId, int commandId, string userId, CancellationToken cancellationToken);
        Task<DeviceCheckInResponseDto> CheckInAsync(DeviceCheckInRequestDto request, string deviceAccessKey, CancellationToken cancellationToken);
        Task<WateringCommandResponseDto> AcknowledgeAsync(int commandId, string deviceAccessKey, CancellationToken cancellationToken);
        Task<WateringCommandResponseDto> ReportResultAsync(int commandId, DeviceWateringCommandResultRequestDto request, string deviceAccessKey, CancellationToken cancellationToken);
    }
}
