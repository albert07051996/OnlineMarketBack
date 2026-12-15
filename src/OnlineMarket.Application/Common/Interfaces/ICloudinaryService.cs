namespace OnlineMarket.Application.Common.Interfaces;

public record CloudinaryUploadResult(string Url, string PublicId);

public record ImageUploadRequest(Stream Content, string FileName, string ContentType);

public interface ICloudinaryService
{
    Task<CloudinaryUploadResult> UploadImageAsync(ImageUploadRequest request, string folder, CancellationToken ct = default);
    Task<bool> DeleteImageAsync(string publicId, CancellationToken ct = default);
}
