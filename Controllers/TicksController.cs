using System.ComponentModel.DataAnnotations;
using DataCollectorService.Interfaces;
using DataCollectorService.Models;
using DataCollectorService.Dtos.Requests;
using DataCollectorService.Dtos.Responses;
using Microsoft.AspNetCore.Mvc;
namespace DataCollectorService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class TicksController : ControllerBase
    {
        private readonly ITickService _tickService;
        private readonly ILogger<TicksController> _logger;

        public TicksController(ITickService tickService, ILogger<TicksController> logger)
        {
            _tickService = tickService ?? throw new ArgumentNullException(nameof(tickService));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
        }

        [HttpGet]
        public async Task<ActionResult<TicksResponse>> GetTicksByDates(
            [FromQuery, Required] string symbol,
            [FromQuery, Required] DateTime start,
            [FromQuery, Required] DateTime end,
            [FromQuery] int limit = 1000,
            [FromQuery] int offset = 0)
        {
            if (string.IsNullOrWhiteSpace(symbol))
                return BadRequest("Symbol is required.");

            if (end <= start)
                return BadRequest("End date must be after start date.");

            if (limit <= 0 || limit > 10000)
                return BadRequest("Limit must be between 1 and 10000.");

            if (offset < 0)
                return BadRequest("Offset must be non-negative.");

            var timeDiff = end - start;
            if (timeDiff.TotalDays > 30)
                return BadRequest("Date range cannot exceed 30 days.");

            try
            {
                _logger.LogInformation("Retrieving ticks for {Symbol} from {Start} to {End} (limit: {Limit}, offset: {Offset})", 
                    symbol, start, end, limit, offset);

                var ticks = await _tickService.GetTicksByDatesDynamicAsync(symbol, start, end, limit, offset);
                
                var totalCount = await _tickService.GetTicksCountAsync(symbol, start, end);

                var firstTick = await _tickService.GetFirstTickAsync(symbol);
                var lastTick = await _tickService.GetLastTickAsync(symbol);

                var response = new TicksResponse
                {
                    Data = ticks,
                    Pagination = new PaginationInfo
                    {
                        Limit = limit,
                        Offset = offset,
                        TotalCount = totalCount,
                        HasMore = (offset + limit) < totalCount
                    },
                    Metadata = new TicksMetadata
                    {
                        Symbol = symbol,
                        RequestedStart = start,
                        RequestedEnd = end,
                        ActualStart = ticks.Count > 0 ? ticks[0].ExecutionTime : (DateTime?)null,
                        ActualEnd = ticks.Count > 0 ? ticks[^1].ExecutionTime : (DateTime?)null,
                        FirstAvailableTick = firstTick?.ExecutionTime,
                        LastAvailableTick = lastTick?.ExecutionTime,
                        TableExists = await _tickService.TickTableExistsAsync(symbol)
                    }
                };

                _logger.LogInformation("Retrieved {Count} ticks for {Symbol} (total available: {TotalCount})", 
                    ticks.Count, symbol, totalCount);

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error retrieving ticks for {Symbol}", symbol);
                return StatusCode(500, $"Error fetching tick data: {ex.Message}");
            }
        }

        [HttpGet("{symbol}/info")]
        public async Task<ActionResult<TicksInfoResponse>> GetTicksInfo(string symbol)
        {
            if (string.IsNullOrWhiteSpace(symbol))
                return BadRequest("Symbol is required.");

            try
            {
                var tableExists = await _tickService.TickTableExistsAsync(symbol);
                
                if (!tableExists)
                {
                    return Ok(new TicksInfoResponse
                    {
                        Symbol = symbol,
                        TableExists = false,
                        Message = $"No tick data available for symbol {symbol}"
                    });
                }

                var firstTick = await _tickService.GetFirstTickAsync(symbol);
                var lastTick = await _tickService.GetLastTickAsync(symbol);

                int totalCount = 0;
                if (firstTick != null && lastTick != null)
                {
                    totalCount = await _tickService.GetTicksCountAsync(symbol, firstTick.ExecutionTime, lastTick.ExecutionTime);
                }

                var response = new TicksInfoResponse
                {
                    Symbol = symbol,
                    TableExists = true,
                    FirstAvailableTick = firstTick?.ExecutionTime,
                    LastAvailableTick = lastTick?.ExecutionTime,
                    TotalTicksCount = totalCount,
                    DataSpanDays = firstTick != null && lastTick != null 
                        ? (lastTick.ExecutionTime - firstTick.ExecutionTime).TotalDays 
                        : 0
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting ticks info for {Symbol}", symbol);
                return StatusCode(500, $"Error getting tick info: {ex.Message}");
            }
        }

        [HttpPost("batch")]
        public async Task<ActionResult<SaveTicksResponse>> SaveTicksBatch([FromBody] SaveTicksRequest request)
        {
            if (request == null || request.Ticks == null || request.Ticks.Count == 0)
                return BadRequest("Ticks data is required.");

            if (request.Ticks.Count > 10000)
                return BadRequest("Cannot save more than 10000 ticks in one batch.");

            try
            {
                _logger.LogInformation("Saving batch of {Count} ticks", request.Ticks.Count);

                await _tickService.SaveTicksBatchAsync(request.Ticks);

                var response = new SaveTicksResponse
                {
                    Success = true,
                    SavedCount = request.Ticks.Count,
                    Message = $"Successfully saved {request.Ticks.Count} ticks"
                };

                _logger.LogInformation("Successfully saved batch of {Count} ticks", request.Ticks.Count);
                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error saving batch of {Count} ticks", request.Ticks?.Count ?? 0);
                
                var response = new SaveTicksResponse
                {
                    Success = false,
                    SavedCount = 0,
                    Message = $"Error saving ticks: {ex.Message}"
                };
                
                return StatusCode(500, response);
            }
        }
    }
}
