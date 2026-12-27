using BeautyBookingSystem.Application.Interfaces;
using CloudinaryDotNet;
using CloudinaryDotNet.Actions;
using Microsoft.Extensions.Configuration;

public class CloudinaryService : ICloudinaryService
{
    private readonly string? _cloudName;
    private readonly string? _apiKey;
    private readonly string? _apiSecret;

    public CloudinaryService(IConfiguration config)
    {
        _cloudName = config["Cloudinary:CloudName"];
        _apiKey = config["Cloudinary:ApiKey"];
        _apiSecret = config["Cloudinary:ApiSecret"];
    }

    public async Task<string> UploadImageAsync(
        Stream fileStream,
        string fileName,
        string folderName = "general")
    {
        if (string.IsNullOrWhiteSpace(_cloudName) ||
            string.IsNullOrWhiteSpace(_apiKey) ||
            string.IsNullOrWhiteSpace(_apiSecret))
        {
            throw new InvalidOperationException(
                "Chưa cấu hình Cloudinary. Cần cấu hình CloudName, ApiKey và ApiSecret để tải ảnh lên.");
        }

        var cloudinary = new Cloudinary(new Account(_cloudName, _apiKey, _apiSecret));
        var uploadParams = new ImageUploadParams
        {
            File = new FileDescription(fileName, fileStream),
            Folder = folderName
        };

        var result = await cloudinary.UploadAsync(uploadParams);
        if (result.StatusCode == System.Net.HttpStatusCode.OK)
        {
            return result.SecureUrl.ToString();
        }

        throw new InvalidOperationException(
            $"Upload image failed: {result.Error?.Message}");
    }
}