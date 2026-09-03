using kangla.Domain.Entities;

namespace kangla.Domain.Interfaces
{
    public interface IImageRepository
    {
        Task<MediaImage?> GetImageAsync(Guid imageId, string userId, CancellationToken cancellationToken);
        Task<MediaImage> AddImageAsync(MediaImage image, CancellationToken cancellationToken);
        Task<bool> DeleteImageAsync(Guid imageId, string userId, CancellationToken cancellationToken);
        Task<string?> GetImageETagAsync(Guid imageId, string userId, CancellationToken cancellationToken);
    }
}
