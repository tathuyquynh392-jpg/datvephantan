
using System.Text;
using System.Text.Json;
using Booking.Contracts.Messages;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace BookingWorker;

public class Worker(
    ILogger<Worker> logger,
    IConfiguration configuration) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var rabbitConfig = configuration.GetSection("RabbitMQ");

        var factory = new ConnectionFactory
        {
            HostName = rabbitConfig["HostName"] ?? "localhost",
            Port = rabbitConfig.GetValue<int>("Port", 5672),
            UserName = rabbitConfig["UserName"] ?? "guest",
            Password = rabbitConfig["Password"] ?? "guest"
        };

        await using var connection =
            await factory.CreateConnectionAsync(stoppingToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: stoppingToken);

        var requestQueue = rabbitConfig["RequestQueue"]!;
        var resultQueue = rabbitConfig["ResultQueue"]!;

        // Khai báo queue nhận yêu cầu đặt vé
        await channel.QueueDeclareAsync(
            queue: requestQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        // Khai báo queue gửi kết quả xử lý
        await channel.QueueDeclareAsync(
            queue: resultQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            try
            {
                var body = eventArgs.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);

                var request =
                    JsonSerializer.Deserialize<BookingRequestedMessage>(json);

                if (request == null)
                    throw new InvalidOperationException("Invalid booking message.");

                logger.LogInformation(
                    "Received booking request: {BookingId}",
                    request.BookingId);

                // Kiểm tra dữ liệu yêu cầu
                bool success =
                    request.BookingId != Guid.Empty &&
                    request.EventId != Guid.Empty &&
                    !string.IsNullOrWhiteSpace(request.UserId) &&
                    request.Quantity > 0;

                var result = new BookingProcessedMessage
                {
                    BookingId = request.BookingId,
                    Success = success,
                    Status = success ? "Confirmed" : "Rejected",
                    Message = success
                        ? "Booking processed successfully."
                        : "Invalid booking information.",
                    ProcessedAt = DateTimeOffset.UtcNow
                };

                // Chuyển kết quả thành JSON
                var resultJson = JsonSerializer.Serialize(result);
                var resultBody = Encoding.UTF8.GetBytes(resultJson);

                // Gửi kết quả sang queue booking-results
                await channel.BasicPublishAsync(
                    exchange: "",
                    routingKey: resultQueue,
                    mandatory: false,
                    basicProperties: new BasicProperties
                    {
                        Persistent = true
                    },
                    body: resultBody,
                    cancellationToken: stoppingToken);

                // Xác nhận đã xử lý xong message
                await channel.BasicAckAsync(
                    deliveryTag: eventArgs.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);

                logger.LogInformation(
                    "Booking {BookingId}: {Status}",
                    result.BookingId,
                    result.Status);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing booking request.");

                // Không đưa message lỗi trở lại queue để tránh lặp vô hạn
                await channel.BasicNackAsync(
                    deliveryTag: eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: requestQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "BookingWorker is listening on queue: {Queue}",
            requestQueue);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
