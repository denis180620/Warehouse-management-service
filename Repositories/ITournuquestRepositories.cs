using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using ResultsApiCalculation.ClassCraete;
using WebCompositionService.Server.Common;

namespace WebCompositionService.Server.Repositories
{
    public interface ITourniquestRepository
    {
        Task<Tourniquest> GetByNameAsync(string name);
        Task<Tourniquest> GetByNameWithCompositionAsync(string name);
        Task<List<TourniquestLowStockDto>> GetLowStockItemAsync(int quantity);
        Task AddAsync(Tourniquest tourniquest);
        Task UpdateAsync(Tourniquest tourniqiest);
        Task DeleteAsync(Tourniquest tourniqiest);
        Task<bool> SaveChangesAsync();
        Task<int> AddToQuantityWithVersionAsync(string name, int quantity, Guid expectedVersion);
        Task<int> RemoveFromQuantityWithVersionAsync(string name, int quantity, Guid expecetedVersion);
        Task<Guid> GetCurrentVersionAsync(string name);
    }

    public class TourniquestRepository : ITourniquestRepository
    {
        private readonly OptionsDatabase _context;
        private readonly ILogger<TourniquestRepository> _logger;

        public static Guid GenerateNewVersion()
        {
            return Guid.NewGuid();

        }

       

        public TourniquestRepository(OptionsDatabase context, ILogger<TourniquestRepository> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<Tourniquest> GetByNameAsync(string name)
        {
            return await _context.Tourniquests
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Name == name);
        }

        public async Task<Tourniquest> GetByNameWithCompositionAsync(string name)
        {
            return await _context.Tourniquests
                .Include(item => item.Composition)
                .AsNoTracking()
                .FirstOrDefaultAsync(item => item.Name == name);
        }

        public async Task<List<TourniquestLowStockDto>> GetLowStockItemAsync(int quantity)
        {
            return await _context.Tourniquests
                .Where(item => item.QuantityRemainder <= quantity)
                .Select(item => new TourniquestLowStockDto
                {
                    Name = item.Name,
                    QuantityRemainder = item.QuantityRemainder,
                    QuantityWires = item.QuantityWires,
                    Composition = item.Composition
                })
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task AddAsync(Tourniquest tourniquest)
        {
            if (tourniquest.Version == Guid.Empty)
            {
                tourniquest.Version = GenerateNewVersion();
            }

            tourniquest.CreateAt = DateTime.UtcNow;
            tourniquest.LastModified = DateTime.UtcNow;
            await _context.Tourniquests.AddAsync(tourniquest);
        }

        public Task UpdateAsync(Tourniquest tourniquest)
        {
            tourniquest.LastModified = DateTime.UtcNow;
            tourniquest.Version = GenerateNewVersion();
            _context.Tourniquests.Update(tourniquest);
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Tourniquest tourniquest)
        {
            _context.Tourniquests.Remove(tourniquest);
            return Task.CompletedTask;
        }

        public async Task<bool> SaveChangesAsync()
        {
            try
            {
                await _context.SaveChangesAsync();
                return true;
            }
            catch (DbUpdateException ex)
            {
                _logger.LogError(ex, "Ошибка при сохранении изменений");
                throw;
            }
        }

        public async Task<int> AddToQuantityWithVersionAsync(string name, int quantity, Guid expectedVersion)
        {
            var newVersion = GenerateNewVersion();
            var lastModified = DateTime.UtcNow;
            var result = await _context.Tourniquests
                .Where(t => t.Name == name && t.Version == expectedVersion) 
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(t => t.QuantityRemainder, t => t.QuantityRemainder + quantity)
                    .SetProperty(t => t.QuantityProduct, t => t.QuantityProduct + quantity)
                    .SetProperty(t => t.QuantityWires, t => t.QuantityWires - quantity)
                    .SetProperty(t => t.Version, newVersion)
                    .SetProperty(t => t.LastModified, lastModified));

            return result;
        }
        public async Task<int> RemoveFromQuantityWithVersionAsync(string name, int quantity, Guid expectedVersion)
        {
            var newVersion = GenerateNewVersion();
            var lastModified = DateTime.UtcNow;

            var result = await _context.Tourniquests
                .Where(t => t.Name == name && t.Version == expectedVersion)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(t => t.QuantityRemainder, t => t.QuantityRemainder - quantity)
                    .SetProperty(t => t.QuantityCar, t => t.QuantityCar + quantity)
                    .SetProperty(t => t.Version, newVersion)
                    .SetProperty(t => t.LastModified, lastModified));

            return result;
        }

        public async Task<Guid> GetCurrentVersionAsync(string name)
        {
            return await _context.Tourniquests.Where(item => item.Name == name).Select(item => item.Version)
                .FirstOrDefaultAsync();
        }
    }
}