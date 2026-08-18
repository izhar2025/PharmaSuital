using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Services.Implementations
{
    // ========================================================================
    // FILE SERVICE IMPLEMENTATION
    // ========================================================================
    public class FileService : IFileService
    {
        private readonly IConfiguration _configuration;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<FileService> _logger;

        public FileService(IConfiguration configuration, IWebHostEnvironment environment, ILogger<FileService> logger)
        {
            _configuration = configuration;
            _environment = environment;
            _logger = logger;
        }

        public async Task<string> SavePrescriptionImageAsync(IFormFile file, string uniqueToken)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return null;

                var allowedExtensions = _configuration.GetSection("AppSettings:AllowedPrescriptionExtensions").Get<string[]>()
                    ?? Array.Empty<string>();
                if (!ValidateFileExtension(file, allowedExtensions))
                {
                    _logger.LogWarning("Rejected prescription upload {FileName}: extension not in allow-list", file.FileName);
                    return null;
                }

                var maxSize = _configuration.GetValue<long?>("AppSettings:MaxPrescriptionFileSize") ?? long.MaxValue;
                if (!ValidateFileSize(file, maxSize))
                {
                    _logger.LogWarning("Rejected prescription upload {FileName}: size {Size} exceeds limit {MaxSize}", file.FileName, file.Length, maxSize);
                    return null;
                }

                var uploadPath = _configuration["AppSettings:PrescriptionUploadPath"];
                var fullPath = Path.Combine(_environment.ContentRootPath, uploadPath);

                if (!Directory.Exists(fullPath))
                {
                    Directory.CreateDirectory(fullPath);
                }

                var fileName = $"{uniqueToken}_{DateTime.UtcNow:yyyyMMddHHmmss}{Path.GetExtension(file.FileName)}";
                var filePath = Path.Combine(fullPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                return Path.Combine(uploadPath, fileName).Replace("wwwroot", "").Replace("\\", "/");
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to save prescription image {FileName}", file?.FileName);
                return null;
            }
        }

        public async Task<bool> DeleteFileAsync(string filePath)
        {
            try
            {
                var fullPath = Path.Combine(_environment.ContentRootPath, "wwwroot", filePath.TrimStart('/'));
                if (File.Exists(fullPath))
                {
                    await Task.Run(() => File.Delete(fullPath));
                    return true;
                }
                return false;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete file {FilePath}", filePath);
                return false;
            }
        }

        public bool ValidateFileExtension(IFormFile file, string[] allowedExtensions)
        {
            if (file == null) return false;
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            return allowedExtensions.Contains(extension);
        }

        public bool ValidateFileSize(IFormFile file, long maxSize)
        {
            if (file == null) return false;
            return file.Length <= maxSize;
        }
    }
}
