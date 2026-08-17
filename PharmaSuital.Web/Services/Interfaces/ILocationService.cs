using PharmaSuital.Models.Entities;

namespace PharmaSuital.Web.Services.Interfaces
{
    // Location Service Interface
    public interface ILocationService
    {
        Task<IEnumerable<Location>> GetAllLocationsAsync();
        Task<Location> GetLocationByIdAsync(int id);
        Task<IEnumerable<Location>> GetLocationsByTypeAsync(string type);
        Task<bool> CreateLocationAsync(Location location);
        Task<bool> UpdateLocationAsync(Location location);
        Task<bool> DeleteLocationAsync(int id);
        Task<int> GetTotalStockAtLocationAsync(int locationId);
    }
}
