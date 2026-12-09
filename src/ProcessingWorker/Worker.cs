using System.Text;
using System.Text.Json;
using FileProcessing.Shared;
using Microsoft.Extensions.Options;
using ProcessingWorker.Messaging;
using ProcessingWorker.Processing;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace ProcessingWorker;

/// <summary>
/// BackgroundService ket noi RabbitMQ, nhan Job tu queue file-processing-queue
/// va giao cho JobProcessor xu ly.
///
/// Co che an toan:
/// - autoAck = false: chi ack khi xu ly xong (hoac da dua Job di noi khac).
///   Neu Worker bi tat/ crash giua chung, RabbitMQ se tra message lai queue.
/// - Loi tam thoi: dua lai vao queue voi header x-retry-count, toi da MaxRetries lan.
/// - Loi sau MaxRetries: chuyen sang queue FailedQueueName de khong lam mat Job.
/// </summary>
public sealed class Worker : BackgroundService
{
    private const string RetryHeader = "x-retry-count";
    private const string ErrorHeader = "x-error";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    private readonly RabbitMqOptions _options;
    private readonly JobProcessor _processor;
    private readonly ILogger<Worker> _logger;

    private IConnection? _connection;
    private IChannel? _channel;

    public Worker(
        IOptions<RabbitMqOptions> options,
        JobProcessor processor,
        ILogger<Worker> logger)
    {
        _options = options.Value;
        _processor = processor;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await StartConsumerAsync(stoppingToken);

                // Giu hosted service chay cho den khi ung dung dung.
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Khong the khoi dong Worker. Thu lai sau 5 giay.");

                await DisposeConnectionAsync();

                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(5), stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private async Task StartConsumerAsync(CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(_options.Password))
        {
            throw new InvalidOperationException(
                "Thieu mat khau RabbitMQ. Hay dat bang: " +
                "dotnet user-secrets set \"RabbitMq:Password\" \"<mat-khau>\" --project src/ProcessingWorker " +
                "hoac bien moi truong RabbitMq__Password.");
        }

        var factory = new ConnectionFactory
        {
            HostName = _options.HostName,
            Port = _options.Port,
            UserName = _options.UserName,
            Password = _options.Password,
            AutomaticRecoveryEnabled = true,
            ClientProvidedName = "ProcessingWorker"
        };

        _connection = await factory.CreateConnectionAsync(cancellationToken);
        _channel = await _connection.CreateChannelAsync(cancellationToken: cancellationToken);

        _channel.ChannelShutdownAsync += (_, args) =>
        {
            _logger.LogWarning(
                "RabbitMQ channel shutdown: {ReplyText}",
                args.ReplyText);

            return Task.CompletedTask;
        };

        await _channel.BasicQosAsync(
            prefetchSize: 0,
            prefetchCount: _options.PrefetchCount,
            global: false,
            cancellationToken: cancellationToken);

        await _channel.QueueDeclareAsync(
            queue: _options.QueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        await _channel.QueueDeclareAsync(
            queue: _options.FailedQueueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var consumer = new AsyncEventingBasicConsumer(_channel);
        consumer.ReceivedAsync += OnMessageAsync;

        await _channel.BasicConsumeAsync(
            queue: _options.QueueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: cancellationToken);

        _logger.LogInformation(
            "Worker da ket noi {HostName}:{Port} va dang lang nghe queue {QueueName}",
            _options.HostName,
            _options.Port,
            _options.QueueName);
    }

    private async Task OnMessageAsync(object sender, BasicDeliverEventArgs args)
    {
        var channel = _channel;

        if (channel is null)
        {
            return;
        }

        try
        {
            var job = JsonSerializer.Deserialize<FileJob>(
                args.Body.Span,
                JsonOptions);

            if (job is null)
            {
                throw new InvalidOperationException("Message khong chua du lieu Job hop le.");
            }

            await _processor.ProcessAsync(job, CancellationToken.None);

            await channel.BasicAckAsync(
                deliveryTag: args.DeliveryTag,
                multiple: false,
                cancellationToken: CancellationToken.None);
        }
        catch (Exception ex)
        {
            await HandleFailureAsync(channel, args, ex);
        }
    }

    private async Task HandleFailureAsync(
        IChannel channel,
        BasicDeliverEventArgs args,
        Exception exception)
    {
        var attempt = GetRetryCount(args.BasicProperties);

        if (attempt < _options.MaxRetries)
        {
            var nextAttempt = attempt + 1;

            _logger.LogWarning(
                exception,
                "Xu ly Job that bai (lan {Attempt}/{MaxRetries}). Dua lai vao queue {QueueName}.",
                nextAttempt,
                _options.MaxRetries,
                _options.QueueName);

            await RepublishAsync(
                channel,
                args,
                queueName: _options.QueueName,
                retryCount: nextAttempt,
                error: null);

            // Da dua message moi vao queue -> ack message cu de khong bi trung.
            await channel.BasicAckAsync(
                deliveryTag: args.DeliveryTag,
                multiple: false,
                cancellationToken: CancellationToken.None);

            return;
        }

        _logger.LogError(
            exception,
            "Job that bai sau {Attempts} lan xu ly. Chuyen vao queue {FailedQueueName}.",
            _options.MaxRetries + 1,
            _options.FailedQueueName);

        await RepublishAsync(
            channel,
            args,
            queueName: _options.FailedQueueName,
            retryCount: _options.MaxRetries,
            error: exception.Message);

        await channel.BasicAckAsync(
            deliveryTag: args.DeliveryTag,
            multiple: false,
            cancellationToken: CancellationToken.None);
    }

    private static async Task RepublishAsync(
        IChannel channel,
        BasicDeliverEventArgs args,
        string queueName,
        int retryCount,
        string? error)
    {
        var headers = new Dictionary<string, object?>();

        if (args.BasicProperties.Headers is not null)
        {
            foreach (var header in args.BasicProperties.Headers)
            {
                headers[header.Key] = header.Value;
            }
        }

        headers[RetryHeader] = retryCount;

        if (error is not null)
        {
            headers[ErrorHeader] = error.Length <= 500 ? error : error[..500];
        }

        var properties = new BasicProperties
        {
            ContentType = args.BasicProperties.ContentType ?? "application/json",
            ContentEncoding = args.BasicProperties.ContentEncoding,
            DeliveryMode = DeliveryModes.Persistent,
            MessageId = args.BasicProperties.MessageId,
            Timestamp = args.BasicProperties.Timestamp,
            Headers = headers
        };

        await channel.BasicPublishAsync(
            exchange: string.Empty,
            routingKey: queueName,
            mandatory: false,
            basicProperties: properties,
            body: args.Body,
            cancellationToken: CancellationToken.None);
    }

    private static int GetRetryCount(IReadOnlyBasicProperties properties)
    {
        if (properties.Headers is null
            || !properties.Headers.TryGetValue(RetryHeader, out var value)
            || value is null)
        {
            return 0;
        }

        return value switch
        {
            int number => number,
            long number => (int)number,
            short number => number,
            byte number => number,
            byte[] bytes when int.TryParse(Encoding.UTF8.GetString(bytes), out var parsed) => parsed,
            _ => 0
        };
    }

    public override async Task StopAsync(CancellationToken cancellationToken)
    {
        await base.StopAsync(cancellationToken);
        await DisposeConnectionAsync();
    }

    private async Task DisposeConnectionAsync()
    {
        try
        {
            if (_channel is not null)
            {
                await _channel.DisposeAsync();
                _channel = null;
            }

            if (_connection is not null)
            {
                await _connection.DisposeAsync();
                _connection = null;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Loi khi dong ket noi RabbitMQ.");
        }
    }
}
