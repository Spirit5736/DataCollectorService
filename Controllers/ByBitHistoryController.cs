using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Mvc;

namespace DataCollectorService.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ByBitHistoryController : ControllerBase
    {
        private readonly IConfiguration _configuration;
        public ByBitHistoryController(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        [HttpGet("closed-orders")]
        public async Task<IActionResult> GetClosedOrders([FromQuery] int limit = 50, [FromQuery] string? symbol = null)
        {
            string apiKey = _configuration["Bybit:ApiKey"] ?? throw new ArgumentNullException("Bybit:ApiKey not configured");
            string apiSecret = _configuration["Bybit:ApiSecret"] ?? throw new ArgumentNullException("Bybit:ApiSecret not configured");
            string baseUrl = _configuration["Bybit:BaseUrl"] ?? "https://api.bybit.com";

            var category = "linear";
            var recvWindow = "5000";
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();

            var queryParams = new SortedDictionary<string, string>
            {
                { "category", category },
                { "limit", limit.ToString() }
            };

            if (!string.IsNullOrEmpty(symbol))
            {
                queryParams.Add("symbol", symbol);
            }

            var queryString = string.Join("&", queryParams.Select(p => $"{p.Key}={p.Value}"));
            var signaturePayload = timestamp + apiKey + recvWindow + queryString;
            var signature = Sign(signaturePayload, apiSecret);
            var requestUrl = $"{baseUrl}/v5/order/history?{queryString}";

            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("X-BAPI-API-KEY", apiKey);
            client.DefaultRequestHeaders.Add("X-BAPI-SIGN", signature);
            client.DefaultRequestHeaders.Add("X-BAPI-TIMESTAMP", timestamp);
            client.DefaultRequestHeaders.Add("X-BAPI-RECV-WINDOW", recvWindow);

            var response = await client.GetAsync(requestUrl);
            var content = await response.Content.ReadAsStringAsync();

            Console.WriteLine($"[Bybit] Status: {response.StatusCode}");
            Console.WriteLine($"[Bybit] Payload: {signaturePayload}");
            Console.WriteLine($"[Bybit] Signature: {signature}");

            return Content(content, "application/json");
        }

        [HttpGet("order/{orderId}")]
        public async Task<IActionResult> GetOrderById(string orderId)
        {
            string apiKey = _configuration["Bybit:ApiKey"] ?? throw new ArgumentNullException("Bybit:ApiKey not configured");
            string apiSecret = _configuration["Bybit:ApiSecret"] ?? throw new ArgumentNullException("Bybit:ApiSecret not configured");
            string baseUrl = _configuration["Bybit:BaseUrl"] ?? "https://api.bybit.com";

            var category = "linear";
            var recvWindow = "5000";
            var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();

            var queryParams = new SortedDictionary<string, string>
            {
                { "category", category },
                { "orderId", orderId }
            };

            var queryString = string.Join("&", queryParams.Select(p => $"{p.Key}={p.Value}"));
            var signaturePayload = timestamp + apiKey + recvWindow + queryString;
            var signature = Sign(signaturePayload, apiSecret);
            var requestUrl = $"{baseUrl}/v5/order/realtime?{queryString}";

            using var client = new HttpClient();
            client.DefaultRequestHeaders.Add("X-BAPI-API-KEY", apiKey);
            client.DefaultRequestHeaders.Add("X-BAPI-SIGN", signature);
            client.DefaultRequestHeaders.Add("X-BAPI-TIMESTAMP", timestamp);
            client.DefaultRequestHeaders.Add("X-BAPI-RECV-WINDOW", recvWindow);

            var response = await client.GetAsync(requestUrl);
            var content = await response.Content.ReadAsStringAsync();

            Console.WriteLine($"[Bybit] GetOrderById {orderId}: {response.StatusCode}");

            return Content(content, "application/json");
        }

        [HttpPost("update-order/{orderId}")]
        public async Task<IActionResult> UpdateOrderStatus(string orderId)
        {
            try
            {
                var orderResponse = await GetOrderById(orderId);
                if (orderResponse is ContentResult contentResult)
                {
                    var orderJson = contentResult.Content;
                    if (!string.IsNullOrEmpty(orderJson))
                    {
                        Console.WriteLine($"Order {orderId} data retrieved from Bybit");
                        return Ok(new { 
                            message = $"Order {orderId} data retrieved successfully", 
                            note = "Automatic updates are handled by OrderUpdateService",
                            data = orderJson 
                        });
                    }
                }

                return NotFound($"Order {orderId} not found or invalid response");
            }
            catch (Exception ex)
            {
                return BadRequest($"Error retrieving order {orderId}: {ex.Message}");
            }
        }

        [HttpGet("test-connection")]
        public async Task<IActionResult> TestBybitConnection()
        {
            try
            {
                var response = await GetClosedOrders(5);
                
                if (response is ContentResult contentResult)
                {
                    return Ok(new 
                    { 
                        message = "Bybit API connection successful",
                        status = "Connected",
                        sampleData = contentResult.Content
                    });
                }
                
                return BadRequest("Failed to connect to Bybit API");
            }
            catch (Exception ex)
            {
                return BadRequest($"Bybit API connection failed: {ex.Message}");
            }
        }

        private string Sign(string message, string secret)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(message));
            return BitConverter.ToString(hash).Replace("-", "").ToLower();
        }

    }
}
