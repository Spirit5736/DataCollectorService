using DataCollectorService.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace DataCollectorService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TradeStatsController : ControllerBase
    {
        private readonly ITradeService _tradeService;
        private readonly ILogger<TradeStatsController> _logger;

        public TradeStatsController(ITradeService tradeService, ILogger<TradeStatsController> logger)
        {
            _tradeService = tradeService;
            _logger = logger;
        }

        [HttpGet("open-trades")]
        public async Task<IActionResult> GetOpenTrades()
        {
            try
            {
                var trades = await _tradeService.GetOpenTradesAsync();
                return Ok(new
                {
                    count = trades.Count,
                    trades = trades.Select(t => new
                    {
                        id = t.Id,
                        orderId = t.OrderId,
                        symbol = t.Symbol,
                        position = t.Position,
                        entryPrice = t.EntryPrice,
                        quantity = t.Quantity,
                        takeProfit = t.TakeProfit,
                        stopLoss = t.StopLoss,
                        openDate = t.OpenDate,
                        notes = t.Notes
                    })
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting open trades");
                return BadRequest($"Error: {ex.Message}");
            }
        }

        [HttpGet("closed-trades")]
        public async Task<IActionResult> GetClosedTrades([FromQuery] int limit = 50)
        {
            try
            {
                var trades = await _tradeService.GetClosedTradesAsync(limit);
                return Ok(new
                {
                    count = trades.Count,
                    trades = trades.Select(t => new
                    {
                        id = t.Id,
                        orderId = t.OrderId,
                        symbol = t.Symbol,
                        position = t.Position,
                        entryPrice = t.EntryPrice,
                        quantity = t.Quantity,
                        takeProfit = t.TakeProfit,
                        stopLoss = t.StopLoss,
                        openDate = t.OpenDate,
                        closeDate = t.CloseDate,
                        result = t.Result,
                        profitable = t.Result > 0,
                        notes = t.Notes
                    })
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting closed trades");
                return BadRequest($"Error: {ex.Message}");
            }
        }

        [HttpGet("statistics")]
        public async Task<IActionResult> GetTradeStatistics()
        {
            try
            {
                var (profitable, losses, totalProfit, totalLoss) = await _tradeService.GetTradeStatisticsAsync();
                var totalPnL = await _tradeService.GetTotalProfitAsync();
                var totalTrades = profitable + losses;
                var winRate = totalTrades > 0 ? (decimal)profitable / totalTrades * 100 : 0;

                return Ok(new
                {
                    summary = new
                    {
                        totalTrades,
                        profitableTrades = profitable,
                        lossTrades = losses,
                        winRate = Math.Round(winRate, 2),
                        totalPnL = Math.Round(totalPnL, 2),
                        totalProfit = Math.Round(totalProfit, 2),
                        totalLoss = Math.Round(totalLoss, 2),
                        averageWin = profitable > 0 ? Math.Round(totalProfit / profitable, 2) : 0,
                        averageLoss = losses > 0 ? Math.Round(totalLoss / losses, 2) : 0
                    }
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting trade statistics");
                return BadRequest($"Error: {ex.Message}");
            }
        }

        [HttpPost("force-update")]
        public async Task<IActionResult> ForceOrderUpdate()
        {
            try
            {
                var openTrades = await _tradeService.GetOpenTradesAsync();
                
                return Ok(new
                {
                    message = "Order update can be triggered manually by calling the OrderUpdateService",
                    openTradesCount = openTrades.Count,
                    openTradeIds = openTrades.Select(t => t.OrderId).Where(id => !string.IsNullOrEmpty(id)).ToList()
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in force update");
                return BadRequest($"Error: {ex.Message}");
            }
        }
    }
}