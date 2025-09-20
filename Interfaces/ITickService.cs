using DataCollectorService.Models;

namespace DataCollectorService.Interfaces
{
    public interface ITickService
    {
        Task SaveTickAsync(Tick tick);

        Task SaveTickDynamicAsync(Tick tick);

        Task SaveTicksBatchAsync(List<Tick> ticks);

        Task<List<Tick>> GetTicksByDatesAsync(string symbol, DateTime start, DateTime end, int limit = 1000, int offset = 0);

        Task<List<TickDynamic>> GetTicksByDatesDynamicAsync(string symbol, DateTime start, DateTime end, int limit = 1000, int offset = 0);

        Task<int> GetTicksCountAsync(string symbol, DateTime start, DateTime end);

        Task<bool> TickTableExistsAsync(string symbol);

        Task<TickDynamic?> GetLastTickAsync(string symbol);

        Task<TickDynamic?> GetFirstTickAsync(string symbol);
    }
}
