using DataCollectorService.Interfaces;
using DataCollectorService.Models;
using DataCollectorService.Services;
using DataCollectorService.Dtos.Requests;
using Microsoft.AspNetCore.Mvc;

namespace DataCollectorService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TradeController : ControllerBase
    {
        private readonly ITradeService _tradeService;

        public TradeController(ITradeService tradeService)
        {
            _tradeService = tradeService;
        }

        [HttpPost]
        public async Task<ActionResult<Trade>> CreateTrade([FromBody] Trade trade)
        {
            try
            {
                var savedTrade = await _tradeService.SaveTradeAsync(trade);
                return CreatedAtAction(nameof(GetTrade), new { id = savedTrade.Id }, savedTrade);
            }
            catch (Exception ex)
            {
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("{id}")]
        public async Task<ActionResult<Trade>> GetTrade(int id)
        {
            var trade = await _tradeService.GetTradeByIdAsync(id);
            if (trade == null)
                return NotFound();
            
            return Ok(trade);
        }

        [HttpPut("close")]
        public async Task<ActionResult<Trade>> CloseTrade([FromBody] CloseTradeRequest request)
        {
            try
            {
                Console.WriteLine($"[TradeController] CloseTrade called with OrderId: {request.OrderId}");
                Console.WriteLine($"[TradeController] Request: Result={request.Result}, CloseDate={request.CloseDate}");
                
                var trade = await _tradeService.UpdateTradeResultAsync(request.OrderId, request.Result, request.CloseDate);
                if (trade == null)
                {
                    Console.WriteLine($"[TradeController] Trade not found for OrderId: {request.OrderId}");
                    return NotFound(new { error = "Trade not found" });
                }
                
                Console.WriteLine($"[TradeController] Trade closed successfully: {trade.Symbol} {trade.Position}");
                return Ok(trade);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[TradeController] Error closing trade: {ex.Message}");
                return BadRequest(new { error = ex.Message });
            }
        }

        [HttpGet("open")]
        public async Task<ActionResult<List<Trade>>> GetOpenTrades()
        {
            Console.WriteLine($"[TradeController] GetOpenTrades called");
            var trades = await _tradeService.GetOpenTradesAsync();
            Console.WriteLine($"[TradeController] Returning {trades.Count} open trades");
            return Ok(trades);
        }

        [HttpGet("closed")]
        public async Task<ActionResult<List<Trade>>> GetClosedTrades([FromQuery] int limit = 100)
        {
            var trades = await _tradeService.GetClosedTradesAsync(limit);
            return Ok(trades);
        }

        [HttpGet("profit")]
        public async Task<ActionResult<decimal>> GetTotalProfit()
        {
            var profit = await _tradeService.GetTotalProfitAsync();
            return Ok(profit);
        }
    }
} 