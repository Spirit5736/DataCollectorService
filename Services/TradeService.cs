using DataCollectorService.DbContexts;
using DataCollectorService.Interfaces;
using DataCollectorService.Models;
using Microsoft.EntityFrameworkCore;

namespace DataCollectorService.Services
{
    public class TradeService : ITradeService
    {
        private readonly KlineDbContext _context;

        public TradeService(KlineDbContext context)
        {
            _context = context;
        }

        public async Task<Trade> SaveTradeAsync(Trade trade)
        {
            _context.Trades.Add(trade);
            await _context.SaveChangesAsync();
            return trade;
        }

        public async Task<Trade?> GetTradeByIdAsync(int id)
        {
            return await _context.Trades.FirstOrDefaultAsync(t => t.Id == id);
        }

        public async Task<Trade?> UpdateTradeResultAsync(string orderId, decimal result, DateTime closeDate)
        {
            var trade = await _context.Trades.FirstOrDefaultAsync(t => t.OrderId == orderId);
            if (trade != null)
            {
                trade.Result = result;
                trade.CloseDate = closeDate;
                trade.Status = "Closed";
                await _context.SaveChangesAsync();
            }
            return trade;
        }

        public async Task<List<Trade>> GetOpenTradesAsync()
        {
            return await _context.Trades
                .Where(t => t.Status == "Open")
                .OrderByDescending(t => t.OpenDate)
                .ToListAsync();
        }

        public async Task<List<Trade>> GetClosedTradesAsync(int limit = 100)
        {
            return await _context.Trades
                .Where(t => t.Status == "Closed")
                .OrderByDescending(t => t.CloseDate)
                .Take(limit)
                .ToListAsync();
        }

        public async Task<decimal> GetTotalProfitAsync()
        {
            return await _context.Trades
                .Where(t => t.Status == "Closed" && t.Result.HasValue)
                .SumAsync(t => t.Result.Value);
        }

        public async Task<(int profitable, int losses, decimal totalProfit, decimal totalLoss)> GetTradeStatisticsAsync()
        {
            var closedTrades = await _context.Trades
                .Where(t => t.Status == "Closed" && t.Result.HasValue)
                .ToListAsync();

            var profitable = closedTrades.Count(t => t.Result > 0);
            var losses = closedTrades.Count(t => t.Result <= 0);
            var totalProfit = closedTrades.Where(t => t.Result > 0).Sum(t => t.Result.Value);
            var totalLoss = closedTrades.Where(t => t.Result <= 0).Sum(t => t.Result.Value);

            return (profitable, losses, totalProfit, totalLoss);
        }
    }
} 