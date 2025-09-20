using Microsoft.AspNetCore.Mvc;
using DataCollectorService.Interfaces;
using DataCollectorService.Models;

namespace DataCollectorService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class KlinesController : ControllerBase
    {
        private readonly IKlineService _klineService;

        public KlinesController(IKlineService klineService)
        {
            _klineService = klineService;
        }

        [HttpGet]
        public async Task<ActionResult<List<Kline>>> GetKlinesByDates(
            [FromQuery] string symbol,
            [FromQuery] string interval,
            [FromQuery] DateTime start,
            [FromQuery] DateTime end)
        {
            if (string.IsNullOrWhiteSpace(symbol) || string.IsNullOrWhiteSpace(interval))
                return BadRequest("Symbol and interval are required.");
            if (end <= start)
                return BadRequest("End date must be after start date.");

            try
            {
                var klines = await _klineService.GetKlinesByDatesDynamicAsync(symbol, interval, start, end);
                return Ok(klines);
            }
            catch (Exception ex)
            {
                return StatusCode(500, $"Error fetching data: {ex.Message}");
            }
        }

    }
}