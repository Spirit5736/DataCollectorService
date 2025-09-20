using DataCollectorService.Models;

namespace DataCollectorService.Interfaces
{
    public interface ITradeService
    {
        Task<Trade> SaveTradeAsync(Trade trade);
        Task<Trade?> GetTradeByIdAsync(int id);
        Task<Trade?> UpdateTradeResultAsync(string orderId, decimal result, DateTime closeDate);
        Task<List<Trade>> GetOpenTradesAsync();
        Task<List<Trade>> GetClosedTradesAsync(int limit = 100);
        Task<decimal> GetTotalProfitAsync();
        Task<(int profitable, int losses, decimal totalProfit, decimal totalLoss)> GetTradeStatisticsAsync();
    }
}