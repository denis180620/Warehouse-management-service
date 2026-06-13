using Microsoft.EntityFrameworkCore;
using ResultsApiCalculation.ClassCraete;
using static WebCompositionService.Server.DTOModel.CompositionResponse;

namespace WebCompositionService.Server.Repositories
{
    public interface ICompositionRepository
    {
        Task<Composition> GetByNameCompositionAsync(double name);
        Task<Composition> GetByNameTourniquestAsync(string nameTourniquest);
        Task AddCompositionAsync(Composition composition);
        Task DeleteAsync(Composition composition);
        Task UpdateAsync(Composition composition);
        Task<List<CompositionData>> GetCompositionsAsync();
        Task<bool> SaveChengesAsync();
    }
    public class CompositionRepository : ICompositionRepository
    {
        private readonly OptionsDatabase _context;
        private readonly ILogger<CompositionRepository> _logger;

        public CompositionRepository(OptionsDatabase context, ILogger<CompositionRepository> logger)
        {
            _context = context;
            _logger = logger;
        }
        public async Task<Composition> GetByNameCompositionAsync(double name)
        {
            return await _context.Compositions
            .FirstOrDefaultAsync(item => item.Cell == name);
        }
        public async Task<Composition> GetByNameTourniquestAsync(string name)
        {
            return await _context.Compositions
                .FirstOrDefaultAsync(item => item.NameTourniquest == name);
        }
        public async Task AddCompositionAsync(Composition composition)
        {
            await _context.Compositions.AddAsync(composition);
        }
        public Task UpdateAsync(Composition composition)
        {
            _context.Compositions.Update(composition);
           
            return Task.CompletedTask;
        }
        public Task DeleteAsync(Composition composition)
        {
            _context.Compositions.Remove(composition);
            return Task.CompletedTask;
        }
        public async Task<List<CompositionData>> GetCompositionsAsync()
        {
            return await _context.Compositions
                .Where(item => item.NameTourniquest == "0")
                .Select(item => new CompositionData
                {
                    Name  = item.Cell
                })
                .ToListAsync();
        }
        public async Task<bool> SaveChengesAsync()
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
    }
}
