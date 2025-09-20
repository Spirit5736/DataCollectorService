using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using DataCollectorService.Dtos;
using DataCollectorService.Mappers;
using DataCollectorService.Services;
using Microsoft.Extensions.Logging;
using DataCollectorService.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace DataCollectorService.Services
{
    public class RabbitMQService : IDisposable
    {
        private IConnection? _connection;
        private IChannel? _channel;
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<RabbitMQService> _logger;
        private readonly IConfiguration _configuration;
        private readonly string _queueName;
        private readonly string _exchangeName;
        private readonly int _port;
        private CancellationTokenSource? _cancellationToken;
        private Task? _consumerTask;

        public RabbitMQService(IServiceScopeFactory scopeFactory, 
        ILogger<RabbitMQService> logger,
        IConfiguration configuration)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _configuration = configuration;
            _queueName = _configuration["RabbitMQ:QueueName"] ?? "kline_queue";
            _exchangeName = _configuration["RabbitMQ:ExchangeName"] ?? "market.kline";
            _port = int.TryParse(_configuration["RabbitMQ:Port"], out var port) ? port : 5672;
        }

        public async Task InitializeAsync()
        {
            _logger.LogInformation("[RabbitMQService] InitializeAsync started");
            var hostName = _configuration["RabbitMQ:HostName"] ?? "localhost";
            var userName = _configuration["RabbitMQ:UserName"] ?? "guest";
            var password = _configuration["RabbitMQ:Password"] ?? "guest";
            var factory = new ConnectionFactory() {
                HostName = hostName,
                Port = _port,
                UserName = userName,
                Password = password
            };
            _connection = await factory.CreateConnectionAsync();
            _channel = await _connection.CreateChannelAsync();

            await _channel.ExchangeDeclareAsync(exchange: _exchangeName, type: ExchangeType.Fanout, durable: true);
            _logger.LogInformation($"[RabbitMQService] Exchange declared: {_exchangeName}");

            await _channel.QueueDeclareAsync(queue: _queueName, durable: true, exclusive: false, autoDelete: false);
            _logger.LogInformation($"[RabbitMQService] Queue declared: {_queueName}");

            await _channel.QueueBindAsync(queue: _queueName, exchange: _exchangeName, routingKey: "");
            _logger.LogInformation($"[RabbitMQService] Queue bound: {_queueName} -> {_exchangeName}");

            _logger.LogInformation("RabbitMQ service initialized");
        }

        public Task StartConsumingAsync(CancellationToken cancellationToken)
        {
            _logger.LogInformation("[RabbitMQService] StartConsumingAsync called");
            if (_channel == null)
            {
                _logger.LogError("[RabbitMQService] Channel is null in StartConsumingAsync");
                throw new InvalidOperationException("RabbitMQ service not initialized. Call InitializeAsync first.");
            }

            _cancellationToken = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
            _consumerTask = Task.Run(() => ConsumeLoop(_cancellationToken.Token), _cancellationToken.Token);
            _logger.LogInformation("[RabbitMQService] Consumer task started");
            return Task.CompletedTask;
        }

        private async Task ConsumeLoop(CancellationToken cancellationToken)
        {
            _logger.LogInformation("[RabbitMQService] ConsumeLoop started");
            var consumer = new AsyncEventingBasicConsumer(_channel);

            consumer.ReceivedAsync += async (model, eventArg) =>
            {
                try
                {
                    var body = eventArg.Body.ToArray();
                    var message = Encoding.UTF8.GetString(body);

                    _logger.LogInformation("[RabbitMQService] Received message: {Message}", message);

                    var messageDto = JsonSerializer.Deserialize<KlineMessageDto>(message);

                    if (messageDto != null)
                    {
                        var kline = BybitDtoMapper.ToKline(messageDto.KlineData, messageDto.Symbol, messageDto.Interval);

                        using (var scope = _scopeFactory.CreateScope())
                        {
                            var klineService = scope.ServiceProvider.GetRequiredService<IKlineService>();
                            await klineService.SaveKlineDynamicAsync(kline);
                        }

                        _logger.LogInformation("Kline saved successfully for {Symbol} {Interval}",
                            messageDto.Symbol, messageDto.Interval);
                    }
                    else
                    {
                        _logger.LogWarning("[RabbitMQService] Deserialized messageDto is null");
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "[RabbitMQService] Error processing message");
                }
            };

            var consumerTag = await _channel.BasicConsumeAsync(queue: _queueName, autoAck: true, consumer: consumer);
            _logger.LogInformation("Started consuming messages from queue: {QueueName} (consumerTag: {ConsumerTag})", _queueName, consumerTag);

            try
            {
                while (!cancellationToken.IsCancellationRequested)
                {
                    await Task.Delay(500, cancellationToken);
                }
            }
            catch (TaskCanceledException)
            {
                _logger.LogInformation("[RabbitMQService] ConsumeLoop cancelled");
            }
            finally
            {
                if (_channel != null && !string.IsNullOrEmpty(consumerTag))
                {
                    try { await _channel.BasicCancelAsync(consumerTag); } catch { }
                }
                _logger.LogInformation("Stopped consuming messages from queue: {QueueName}", _queueName);
            }
        }

        public void StopConsuming()
        {
            _logger.LogInformation("[RabbitMQService] StopConsuming called");
            _cancellationToken?.Cancel();
            try { _consumerTask?.Wait(); } catch { }
        }

        public void Dispose()
        {
            _logger.LogInformation("[RabbitMQService] Dispose called");
            StopConsuming();
            _channel?.Dispose();
            _connection?.Dispose();
        }
    }
}