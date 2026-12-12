
using System.Text;
using System.Text.Json;
using Booking.Contracts.Messages;
using RabbitMQ.Client;

namespace TicketApi.Services;

public class BookingMessagePublisher(IConfiguration configuration)
{
    public async Task PublishAsync(
        BookingRequestedMessage message,
        CancellationToken cancellationToken = default)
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
            await factory.CreateConnectionAsync(cancellationToken);

        await using var channel =
            await connection.CreateChannelAsync(
                cancellationToken: cancellationToken);

        var requestQueue = rabbitConfig["RequestQueue"]
            ?? "booking-requests";

        await channel.QueueDeclareAsync(
            queue: requestQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: null,
            cancellationToken: cancellationToken);

        var json = JsonSerializer.Serialize(message);
        var body = Encoding.UTF8.GetBytes(json);

        await channel.BasicPublishAsync(
            exchange: "",
            routingKey: requestQueue,
            mandatory: false,
            basicProperties: new BasicProperties
            {
                Persistent = true
            },
            body: body,
            cancellationToken: cancellationToken);
    }
}
