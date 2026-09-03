using kangla.Domain.Entities;

namespace kangla.Application.Images
{
    public interface IImageService
    {
        Task<MediaImage> GetImageAsync(Guid imageId, string userId, CancellationToken cancellationToken);
        Task<MediaImage> CreateImageAsync(MediaImage image, string userId, CancellationToken cancellationToken);
        Task<bool> DeleteImageAsync(Guid imageId, string userId, CancellationToken cancellationToken);
        Task<string?> GetImageETagAsync(Guid imageId, string userId, CancellationToken cancellationToken);
        string GenerateETag(byte[] imageData);
    }
}
