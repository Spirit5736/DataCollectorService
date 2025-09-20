using DataCollectorService.Models;

namespace DataCollectorService.Interfaces
{
    public interface IKlineService
    {
        Task SaveKlineAsync(Kline Kline);
        Task SaveKlineDynamicAsync(Kline kline);
        Task<List<Kline>> GetKlinesByDatesAsync(string symbol, string interval, DateTime start, DateTime end);
        Task<List<KlineDynamic>> GetKlinesByDatesDynamicAsync(string symbol, string interval, DateTime start, DateTime end);
    }
}