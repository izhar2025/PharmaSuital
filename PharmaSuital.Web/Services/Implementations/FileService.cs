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

        public FileService(IConfiguration configuration, IWebHostEnvironment environment)
        {
            _configuration = configuration;
            _environment = environment;
        }

        public async Task<string> SavePrescriptionImageAsync(IFormFile file, string invoiceNumber)
        {
            try
            {
                if (file == null || file.Length == 0)
                    return null;

                var uploadPath = _configuration["AppSettings:PrescriptionUploadPath"];
                var fullPath = Path.Combine(_environment.ContentRootPath, uploadPath);

                if (!Directory.Exists(fullPath))
                {
                    Directory.CreateDirectory(fullPath);
                }

                var fileName = $"{invoiceNumber}_{DateTime.UtcNow:yyyyMMddHHmmss}{Path.GetExtension(file.FileName)}";
                var filePath = Path.Combine(fullPath, fileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await file.CopyToAsync(stream);
                }

                return Path.Combine(uploadPath, fileName).Replace("wwwroot", "").Replace("\\", "/");
            }
            catch
            {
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
            catch
            {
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
