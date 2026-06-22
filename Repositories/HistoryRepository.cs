using WebCompositionService.Server.Common;
using ResultsApiCalculation.ClassCraete;
using Microsoft.EntityFrameworkCore;
namespace HistoryWebComposition
{
    public interface IHistory
    {
        public  Task<HistoryOperation> CreateHistory(HistoryOperation operation);
        public Task<bool> DeleteHistory(HistoryOperation operation);
        public Task<HistoryOperation> GetHsitoryId(int id);
        Task<List<HistoryOperation>> GetHistory(int limit);

        Task<List<HistoryOperation>> GetHistoryPeriod(DateTime? from, DateTime? to,int limit);
        Task<List<HistoryOperation>> GetHistoryPeriodFrom(DateTime? from, int limit);   
        Task<List<HistoryOperation>> GetHistoryPeriodTo(DateTime? to, int limit);
    }

    public class History : IHistory
    {
        private readonly OptionsDatabase _context;

        public History(OptionsDatabase context)
        {
            _context = context;
        }

        public async Task<HistoryOperation> CreateHistory(HistoryOperation operation)
        {
            try{
            await _context.HistoryOperations.AddRangeAsync(operation);

            await _context.SaveChangesAsync();

            return operation;

            }
            catch(Exception error)
            {
                throw new Exception("Ошибка записи", error);
            }
        }
        public async Task<List<HistoryOperation>> GetHistoryPeriod(DateTime? from, DateTime? to,int limit)
        {
            return await _context.HistoryOperations
                        .OrderByDescending(x => x.OccurredAt)
                        .Where(x => x.OccurredAt >= from && x.OccurredAt <= to)
                        .Take(limit)
                        .ToListAsync();
        }
        public async Task<List<HistoryOperation>> GetHistoryPeriodFrom(DateTime? from, int limit)
        {
            return await _context.HistoryOperations
                        .OrderByDescending(x => x.OccurredAt)
                        .Where(x => x.OccurredAt >= from)
                        .Take(limit)
                        .ToListAsync();
        }
        public async Task<List<HistoryOperation>> GetHistoryPeriodTo(DateTime? to, int limit)
        {
            return await _context.HistoryOperations
                        .OrderByDescending(x => x.OccurredAt)
                        .Where(x => x.OccurredAt <= to)
                        .Take(limit)
                        .ToListAsync();
        }
        public async Task<List<HistoryOperation>> GetHistory(int limit)
        {
            return await _context.HistoryOperations
                        .OrderByDescending(x => x.OccurredAt)
                        .Take(limit)
                        .ToListAsync();
        }
        public async Task<bool> DeleteHistory(HistoryOperation operation)
        {
            var result =  _context.HistoryOperations.Remove(operation);
            await _context.SaveChangesAsync();

            return true;
        }
        public async Task<HistoryOperation> GetHsitoryId(int id)
        {
            var history = await _context.HistoryOperations.FirstOrDefaultAsync(h => h.Id == id);
            return history;
        }
    }
}