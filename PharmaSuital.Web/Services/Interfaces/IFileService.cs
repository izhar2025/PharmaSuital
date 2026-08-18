namespace PharmaSuital.Web.Services.Interfaces
{
    // File Service Interface
    public interface IFileService
    {
        Task<string> SavePrescriptionImageAsync(IFormFile file, string uniqueToken);
        Task<bool> DeleteFileAsync(string filePath);
        bool ValidateFileExtension(IFormFile file, string[] allowedExtensions);
        bool ValidateFileSize(IFormFile file, long maxSize);
    }
}
