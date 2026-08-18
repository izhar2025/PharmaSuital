using Microsoft.EntityFrameworkCore;
using PharmaSuital.Data;
using PharmaSuital.Models.Entities;
using PharmaSuital.Web.Services.Interfaces;

namespace PharmaSuital.Web.Services.Implementations
{
    // ========================================================================
    // LOCATION SERVICE IMPLEMENTATION
    // ========================================================================
    public class LocationService : ILocationService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<LocationService> _logger;

        public LocationService(ApplicationDbContext context, ILogger<LocationService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IEnumerable<Location>> GetAllLocationsAsync()
        {
            return await _context.Locations
                .Where(l => l.IsActive)
                .OrderBy(l => l.Name)
                .ToListAsync();
        }

        public async Task<Location> GetLocationByIdAsync(int id)
        {
            return await _context.Locations
                .Include(l => l.Stocks)
                    .ThenInclude(s => s.Product)
                .FirstOrDefaultAsync(l => l.Id == id);
        }

        public async Task<IEnumerable<Location>> GetLocationsByTypeAsync(string type)
        {
            return await _context.Locations
                .Where(l => l.IsActive && l.Type == type)
                .ToListAsync();
        }

        public async Task<bool> CreateLocationAsync(Location location)
        {
            try
            {
                location.CreatedAt = DateTime.UtcNow;
                _context.Locations.Add(location);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to create Location {LocationName}", location.Name);
                return false;
            }
        }

        public async Task<bool> UpdateLocationAsync(Location location)
        {
            try
            {
                _context.Locations.Update(location);
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to update Location {LocationId}", location.Id);
                return false;
            }
        }

        public async Task<bool> DeleteLocationAsync(int id)
        {
            try
            {
                var location = await _context.Locations.FindAsync(id);
                if (location == null) return false;

                // Check if location has stock
                var hasStock = await _context.Stocks.AnyAsync(s => s.LocationId == id && s.Quantity > 0);
                if (hasStock) return false; // Cannot delete location with stock

                location.IsActive = false;
                await _context.SaveChangesAsync();
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to delete Location {LocationId}", id);
                return false;
            }
        }

        public async Task<int> GetTotalStockAtLocationAsync(int locationId)
        {
            return await _context.Stocks
                .Where(s => s.LocationId == locationId)
                .SumAsync(s => s.Quantity);
        }
    }
}
