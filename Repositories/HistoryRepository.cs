using WebCompositionService.Server.Common;
using ResultsApiCalculation.ClassCraete;
using Microsoft.EntityFrameworkCore;
namespace HistoryWebComposition
{
    public interface IHistory
    {
        public  Task<HistoryOperation> CreateHistory(HistoryOperation operation);
        public Task<bool> DeleteHistory(HistoryOperation operation);
        public Task<List<HistoryOperation>> GetHistory();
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
        public async Task<List<HistoryOperation>> GetHistory()
        {
            return await _context.HistoryOperations
                        .OrderByDescending(x => x.OccurredAt)
                        .Take(50)
                        .ToListAsync();
        }
        public async Task<bool> DeleteHistory(HistoryOperation operation)
        {
            var result =  _context.HistoryOperations.Remove(operation);
            await _context.SaveChangesAsync();

            return true;
        }
    }
}