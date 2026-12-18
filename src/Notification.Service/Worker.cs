
using System.Text;
using System.Text.Json;
using Booking.Contracts.Messages;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

namespace Notification.Service;

public class Worker(
    ILogger<Worker> logger,
    IConfiguration configuration) : BackgroundService
{
    protected override async Task ExecuteAsync(
        CancellationToken stoppingToken)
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

        const string exchangeName = "booking-events";
        const string queueName = "notification-queue";

        await channel.ExchangeDeclareAsync(
            exchange: exchangeName,
            type: ExchangeType.Fanout,
            durable: true,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.QueueDeclareAsync(
            queue: queueName,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: stoppingToken);

        await channel.QueueBindAsync(
            queue: queueName,
            exchange: exchangeName,
            routingKey: string.Empty,
            cancellationToken: stoppingToken);

        var consumer = new AsyncEventingBasicConsumer(channel);

        consumer.ReceivedAsync += async (_, eventArgs) =>
        {
            try
            {
                var body = eventArgs.Body.ToArray();
                var json = Encoding.UTF8.GetString(body);

                var message =
                    JsonSerializer.Deserialize<BookingConfirmedMessage>(json);

                if (message == null)
                    throw new InvalidOperationException(
                        "Invalid booking event message.");

                logger.LogInformation(
                    """
                    =================================
                    NOTIFICATION: BOOKING CONFIRMED
                    Booking ID: {BookingId}
                    Event ID: {EventId}
                    User ID: {UserId}
                    Quantity: {Quantity}
                    Confirmed At: {ConfirmedAt}
                    =================================
                    """,
                    message.BookingId,
                    message.EventId,
                    message.UserId,
                    message.Quantity,
                    message.ConfirmedAt);

                await channel.BasicAckAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(ex, "Error processing notification event.");

                await channel.BasicNackAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: queueName,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "Notification.Service is listening on queue: {Queue}",
            queueName);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
