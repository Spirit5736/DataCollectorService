using System.Text.Json;
using DataCollectorService.DbContexts;
using DataCollectorService.Interfaces;
using DataCollectorService.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;

namespace DataCollectorService.Services
{
    public class OrderUpdateService : BackgroundService
    {
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<OrderUpdateService> _logger;
        private readonly HttpClient _httpClient;
        private readonly TimeSpan _updateInterval;
        private readonly IConfiguration _configuration;
        private readonly int _maxOrdersPerRequest;
        
        private readonly string _apiKey;
        private readonly string _apiSecret;
        private readonly string _baseUrl;

        public OrderUpdateService(
            IServiceProvider serviceProvider,
            ILogger<OrderUpdateService> logger,
            HttpClient httpClient,
            IConfiguration configuration)
        {
            _serviceProvider = serviceProvider;
            _logger = logger;
            _httpClient = httpClient;
            _configuration = configuration;
            
            _apiKey = _configuration["Bybit:ApiKey"] ?? throw new ArgumentNullException("Bybit:ApiKey not configured");
            _apiSecret = _configuration["Bybit:ApiSecret"] ?? throw new ArgumentNullException("Bybit:ApiSecret not configured");
            _baseUrl = _configuration["Bybit:BaseUrl"] ?? "https://api.bybit.com";
            
            var intervalMinutes = int.Parse(_configuration["OrderUpdate:IntervalMinutes"] ?? "5");
            _updateInterval = TimeSpan.FromMinutes(intervalMinutes);
            _maxOrdersPerRequest = int.Parse(_configuration["OrderUpdate:MaxOrdersPerRequest"] ?? "100");
            
            _logger.LogInformation("OrderUpdateService configured: Interval={IntervalMinutes}min, MaxOrders={MaxOrders}", 
                intervalMinutes, _maxOrdersPerRequest);
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                try
                {
                    await UpdateOrdersFromBybitAsync();
                    await Task.Delay(_updateInterval, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
                catch (Exception ex)
                {
                    await Task.Delay(TimeSpan.FromMinutes(1), stoppingToken);
                }
            }
        }

        private async Task UpdateOrdersFromBybitAsync()
        {
            using var scope = _serviceProvider.CreateScope();
            var tradeService = scope.ServiceProvider.GetRequiredService<ITradeService>();
            var dbContext = scope.ServiceProvider.GetRequiredService<KlineDbContext>();

            try
            {
                _logger.LogInformation("Starting order update from Bybit API");
                
                var openTrades = await tradeService.GetOpenTradesAsync();
                
                if (!openTrades.Any())
                {
                    _logger.LogInformation("No open trades found to update");
                    return;
                }

                var bybitOrders = await GetOrderHistoryFromBybitAsync();
                
                if (bybitOrders == null)
                {
                    _logger.LogWarning("Failed to get order history from Bybit");
                    return;
                }

                var ordersByOrderId = bybitOrders.ToDictionary(
                    o => o.TryGetProperty("orderId", out var id) ? id.GetString() : string.Empty,
                    o => o);

                int updatedCount = 0;
                foreach (var trade in openTrades)
                {
                    if (string.IsNullOrEmpty(trade.OrderId)) continue;
                    
                    try
                    {
                        if (ordersByOrderId.TryGetValue(trade.OrderId, out var bybitOrder))
                        {
                            await ProcessOrderAsync(bybitOrder, trade, tradeService);
                            updatedCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Error processing order {OrderId}", trade.OrderId);
                    }
                }
                
                _logger.LogInformation("Updated {UpdatedCount} orders from Bybit", updatedCount);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating orders from Bybit");
            }
        }
        
        private async Task<List<JsonElement>?> GetOrderHistoryFromBybitAsync()
        {
            try
            {
                var category = "linear";
                var recvWindow = "5000";
                var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();
                var limit = _maxOrdersPerRequest.ToString();

                var queryParams = new SortedDictionary<string, string>
                {
                    { "category", category },
                    { "limit", limit }
                };

                var queryString = string.Join("&", queryParams.Select(p => $"{p.Key}={p.Value}"));
                var signaturePayload = timestamp + _apiKey + recvWindow + queryString;
                var signature = SignMessage(signaturePayload, _apiSecret);
                var requestUrl = $"{_baseUrl}/v5/order/history?{queryString}";

                using var client = new HttpClient();
                client.DefaultRequestHeaders.Add("X-BAPI-API-KEY", _apiKey);
                client.DefaultRequestHeaders.Add("X-BAPI-SIGN", signature);
                client.DefaultRequestHeaders.Add("X-BAPI-TIMESTAMP", timestamp);
                client.DefaultRequestHeaders.Add("X-BAPI-RECV-WINDOW", recvWindow);

                var response = await client.GetAsync(requestUrl);
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogError("Bybit API error: {StatusCode}, Content: {Content}", response.StatusCode, content);
                    return null;
                }

                var bybitResponse = JsonSerializer.Deserialize<JsonElement>(content);
                
                if (bybitResponse.TryGetProperty("result", out var result) && 
                    result.TryGetProperty("list", out var ordersList))
                {
                    var orders = ordersList.EnumerateArray().ToList();
                    _logger.LogInformation("Retrieved {Count} orders from Bybit API", orders.Count);
                    return orders;
                }
                
                _logger.LogWarning("Unexpected Bybit API response format");
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calling Bybit API");
                return null;
            }
        }
        
        private string SignMessage(string message, string secret)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(message));
            return BitConverter.ToString(hash).Replace("-", "").ToLower();
        }
        
        private async Task<JsonElement?> GetDetailedOrderInfoAsync(string orderId)
        {
            try
            {
                var category = "linear";
                var recvWindow = "5000";
                var timestamp = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString();

                var queryParams = new SortedDictionary<string, string>
                {
                    { "category", category },
                    { "orderId", orderId }
                };

                var queryString = string.Join("&", queryParams.Select(p => $"{p.Key}={p.Value}"));
                var signaturePayload = timestamp + _apiKey + recvWindow + queryString;
                var signature = SignMessage(signaturePayload, _apiSecret);
                var requestUrl = $"{_baseUrl}/v5/order/realtime?{queryString}";

                using var client = new HttpClient();
                client.DefaultRequestHeaders.Add("X-BAPI-API-KEY", _apiKey);
                client.DefaultRequestHeaders.Add("X-BAPI-SIGN", signature);
                client.DefaultRequestHeaders.Add("X-BAPI-TIMESTAMP", timestamp);
                client.DefaultRequestHeaders.Add("X-BAPI-RECV-WINDOW", recvWindow);

                var response = await client.GetAsync(requestUrl);
                var content = await response.Content.ReadAsStringAsync();

                if (!response.IsSuccessStatusCode)
                {
                    _logger.LogWarning("Failed to get detailed order info for {OrderId}: {StatusCode}", orderId, response.StatusCode);
                    return null;
                }

                var bybitResponse = JsonSerializer.Deserialize<JsonElement>(content);
                
                if (bybitResponse.TryGetProperty("result", out var result) && 
                    result.TryGetProperty("list", out var ordersList) &&
                    ordersList.GetArrayLength() > 0)
                {
                    return ordersList[0];
                }
                
                return null;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting detailed order info for {OrderId}", orderId);
                return null;
            }
        }

        private async Task ProcessOrderAsync(JsonElement order, Trade trade, ITradeService tradeService)
        {
            if (!order.TryGetProperty("orderId", out var orderIdElement) ||
                !order.TryGetProperty("orderStatus", out var statusElement))
            {
                _logger.LogWarning("Order missing orderId or orderStatus: {OrderJson}", order.ToString());
                return;
            }

            var orderId = orderIdElement.GetString();
            var orderStatus = statusElement.GetString();
            
            if (IsOrderClosed(orderStatus))
            {
                var detailedOrder = await GetDetailedOrderInfoAsync(orderId);
                if (detailedOrder.HasValue)
                {
                    order = detailedOrder.Value;
                    _logger.LogInformation("Using detailed order info for {OrderId}", orderId);
                }
            }

            if (string.IsNullOrEmpty(orderId) || string.IsNullOrEmpty(orderStatus))
            {
                _logger.LogWarning("Order has empty orderId or orderStatus");
                return;
            }

            if (IsOrderClosed(orderStatus))
            {
                _logger.LogInformation("Processing closed order {OrderId} with status {Status}", orderId, orderStatus);
                
                var resultAmount = CalculateProfitLoss(trade, order);
                
                var isProfitable = resultAmount > 0;
                var tradeType = isProfitable ? "Profitable" : "Loss";
                
                var updatedTrade = await tradeService.UpdateTradeResultAsync(orderId, resultAmount, DateTime.UtcNow);
                
                if (updatedTrade != null)
                {
                    _logger.LogInformation("✅ Order {OrderId} updated: {TradeType} ${Result:F2}", 
                        orderId, tradeType, resultAmount);
                }
                else
                {
                    _logger.LogError("❌ Failed to update order {OrderId}", orderId);
                }
            }
            else
            {
                _logger.LogDebug("Order {OrderId} is still open with status {Status}", orderId, orderStatus);
            }
        }

        private bool IsOrderClosed(string orderStatus)
        {
            var closedStatuses = new[] { "Filled", "Cancelled", "Rejected", "PartiallyFilledCanceled" };
            return closedStatuses.Contains(orderStatus);
        }

        private decimal CalculateProfitLoss(Trade trade, JsonElement order)
        {
            try
            {
                decimal closePrice = 0;
                
                if (order.TryGetProperty("avgPrice", out var avgPriceElement) && 
                    decimal.TryParse(avgPriceElement.GetString(), out var avgPrice) && avgPrice > 0)
                {
                    closePrice = avgPrice;
                }
                else if (order.TryGetProperty("execPrice", out var execPriceElement) && 
                         decimal.TryParse(execPriceElement.GetString(), out var execPrice) && execPrice > 0)
                {
                    closePrice = execPrice;
                }
                else if (order.TryGetProperty("price", out var priceElement) && 
                         decimal.TryParse(priceElement.GetString(), out var price) && price > 0)
                {
                    closePrice = price;
                }
                else
                {
                    _logger.LogWarning("Could not extract close price from order {OrderId}", trade.OrderId);
                    return 0;
                }

                decimal result;
                
                if (trade.Position.Equals("Long", StringComparison.OrdinalIgnoreCase))
                {
                    result = (closePrice - trade.EntryPrice) * trade.Quantity;
                }
                else if (trade.Position.Equals("Short", StringComparison.OrdinalIgnoreCase))
                {
                    result = (trade.EntryPrice - closePrice) * trade.Quantity;
                }
                else
                {
                    _logger.LogWarning("Unknown position type {Position} for trade {OrderId}", trade.Position, trade.OrderId);
                    return 0;
                }
                
                _logger.LogInformation("P&L for {OrderId}: {Position} Entry:{EntryPrice:F6} Close:{ClosePrice:F6} Qty:{Quantity:F6} Result:${Result:F4}",
                    trade.OrderId, trade.Position, trade.EntryPrice, closePrice, trade.Quantity, result);
                
                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error calculating P&L for order {OrderId}", trade.OrderId);
                return 0;
            }
        }
    }
} 