
using System.Text;
using System.Text.Json;
using Booking.Contracts.Messages;
using Booking.Contracts;
using Microsoft.AspNetCore.SignalR;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using TicketApi.Hubs;

namespace TicketApi.Services;

public class BookingResultConsumer(
    IConfiguration configuration,
    BookingStateStore stateStore,
    IHubContext<BookingHub> hubContext,
    BookingEventPublisher eventPublisher,
    ILogger<BookingResultConsumer> logger) : BackgroundService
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

        var resultQueue = rabbitConfig["ResultQueue"]
            ?? "booking-results";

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

                var result =
                    JsonSerializer.Deserialize<BookingProcessedMessage>(json);

                if (result == null)
                    throw new InvalidOperationException(
                        "Invalid booking result message.");

                if (!stateStore.Bookings.TryGetValue(
                    result.BookingId, out var booking))
                {
                    logger.LogWarning(
                        "Booking {BookingId} was not found.",
                        result.BookingId);

                    await channel.BasicAckAsync(
                        eventArgs.DeliveryTag,
                        multiple: false,
                        cancellationToken: stoppingToken);

                    return;
                }

                bool updated = false;

                lock (stateStore.SyncRoot)
                {
                    // Chỉ xử lý booking đang Pending.
                    // Tránh xử lý trùng và hoàn vé nhiều lần.
                    if (booking.Status == "Pending")
                    {
                        booking.Status = result.Success
                            ? "Confirmed"
                            : "Rejected";

                        if (!result.Success)
                        {
                            var ticketEvent = stateStore.Events.FirstOrDefault(
                                e => e.Id == booking.EventId);

                            if (ticketEvent != null)
                            {
                                ticketEvent.AvailableTickets += booking.Quantity;
                            }
                        }

                        updated = true;
                    }
                }

                if (updated)
                {
                    // PHẦN PUB/SUB: Chỉ phát sự kiện khi booking Confirmed.
                    if (result.Success)
                    {
                        var bookingEvent = new BookingConfirmedMessage
                        {
                            BookingId = booking.BookingId,
                            EventId = booking.EventId,
                            UserId = booking.UserId,
                            Quantity = booking.Quantity,
                            ConfirmedAt = result.ProcessedAt
                        };

                        await eventPublisher.PublishAsync(
                            bookingEvent,
                            stoppingToken);

                        logger.LogInformation(
                            "Published BookingConfirmed event for booking {BookingId}",
                            booking.BookingId);
                    }

                    // PHẦN SIGNALR: Thông báo trạng thái booking cho Client.
                    var notification = new
                    {
                        BookingId = booking.BookingId,
                        Status = booking.Status,
                        Message = result.Message,
                        UpdatedAt = result.ProcessedAt
                    };

                    await hubContext.Clients
                        .Group($"booking:{booking.BookingId}")
                        .SendAsync(
                            "BookingStatusChanged",
                            notification,
                            stoppingToken);

                    logger.LogInformation(
                        "Booking {BookingId} updated to {Status}",
                        booking.BookingId,
                        booking.Status);
                }

                // Xác nhận đã nhận và xử lý kết quả.
                await channel.BasicAckAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    cancellationToken: stoppingToken);
            }
            catch (Exception ex)
            {
                logger.LogError(
                    ex,
                    "Error processing booking result.");

                await channel.BasicNackAsync(
                    eventArgs.DeliveryTag,
                    multiple: false,
                    requeue: false,
                    cancellationToken: stoppingToken);
            }
        };

        await channel.BasicConsumeAsync(
            queue: resultQueue,
            autoAck: false,
            consumer: consumer,
            cancellationToken: stoppingToken);

        logger.LogInformation(
            "TicketApi is listening on queue: {Queue}",
            resultQueue);

        await Task.Delay(Timeout.Infinite, stoppingToken);
    }
}
