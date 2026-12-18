
using TicketApi.Services;
using Booking.Contracts;
using Booking.Contracts.Messages;
using TicketApi.Hubs;
using TicketApi.GraphQL;

var builder = WebApplication.CreateBuilder(args);

// Đăng ký SignalR
builder.Services.AddSignalR();

// Đăng ký dịch vụ gửi thông điệp đặt vé
builder.Services.AddSingleton<BookingMessagePublisher>();
// Đăng ký dịch vụ gửi thông điệp xác nhận đặt vé
builder.Services.AddSingleton<BookingEventPublisher>();
// Đăng ký dịch vụ nhận kết quả đặt vé từ RabbitMQ
builder.Services.AddHostedService<BookingResultConsumer>();
// Đăng ký gRPC
builder.Services.AddGrpc();

// Dữ liệu sự kiện giả lập
var events = new List<TicketEvent>
{
    new TicketEvent
    {
        Id = Guid.NewGuid(),
        Name = "Festival âm nhạc mùa hè",
        Location = "Công viên Yên Sở, Hà Nội",
        EventDate = new DateTime(2027, 1, 10, 16, 0, 0),
        Price = 1200000m,
        AvailableTickets = 2000
    },
    new TicketEvent
    {
        Id = Guid.NewGuid(),
        Name = "Hội chợ công nghệ Tech Expo",
        Location = "Cung triển lãm Kiến trúc, Hà Nội",
        EventDate = new DateTime(2027, 1, 15, 9, 0, 0),
        Price = 200000m,
        AvailableTickets = 300
    }
};

// Đăng ký danh sách sự kiện dùng chung cho REST và GraphQL
builder.Services.AddSingleton(events);

// Đăng ký kho lưu trữ booking dùng chung
builder.Services.AddSingleton<BookingStateStore>();

// Đăng ký GraphQL Server
builder.Services
    .AddGraphQLServer()
    .AddQueryType<EventQuery>();

var app = builder.Build();

// Cấu hình phục vụ giao diện Web
app.UseDefaultFiles();
app.UseStaticFiles();

// Đăng ký SignalR Hub
app.MapHub<BookingHub>("/hubs/bookings");

// Đăng ký gRPC Endpoint
app.MapGrpcService<EventGrpcService>();

// Đăng ký GraphQL Endpoint
app.MapGraphQL("/graphql");

// API lấy danh sách sự kiện
app.MapGet("/api/events", () =>
{
    return Results.Ok(events);
});

// API lấy chi tiết một sự kiện
app.MapGet("/api/events/{id:guid}", (Guid id) =>
{
    var ticketEvent = events.FirstOrDefault(e => e.Id == id);

    if (ticketEvent == null)
    {
        return Results.NotFound(new
        {
            message = $"Event with ID {id} not found."
        });
    }

    return Results.Ok(ticketEvent);
});

// API tạo đơn đặt vé
app.MapPost("/api/bookings", async (
    BookingRequest bookingRequest,
    BookingMessagePublisher publisher,
    BookingStateStore stateStore,
    CancellationToken cancellationToken) =>
{
    // Kiểm tra UserId
    if (string.IsNullOrWhiteSpace(bookingRequest.UserId))
    {
        return Results.BadRequest(new
        {
            message = "UserId is required."
        });
    }

    // Kiểm tra số lượng vé
    if (bookingRequest.Quantity <= 0)
    {
        return Results.BadRequest(new
        {
            message = "Quantity must be greater than 0."
        });
    }

    // Tạo đơn đặt vé
    var bookingInfo = new BookingInfo
    {
        BookingId = Guid.NewGuid(),
        EventId = bookingRequest.EventId,
        UserId = bookingRequest.UserId,
        Quantity = bookingRequest.Quantity,
        Status = "Pending"
    };

    TicketEvent? ticketEvent;

    // Kiểm tra và tạm giữ vé
    lock (stateStore.SyncRoot)
    {
        ticketEvent = events.FirstOrDefault(
            e => e.Id == bookingRequest.EventId
        );

        if (ticketEvent == null)
        {
            return Results.NotFound(new
            {
                message = "Event not found."
            });
        }

        if (ticketEvent.AvailableTickets < bookingRequest.Quantity)
        {
            return Results.BadRequest(new
            {
                message = "Not enough tickets available."
            });
        }

        // Tạm giữ số vé
        ticketEvent.AvailableTickets -= bookingRequest.Quantity;

        // Lưu đơn đặt vé
        stateStore.Bookings[bookingInfo.BookingId] = bookingInfo;
    }

    // Tạo message gửi sang RabbitMQ
    var message = new BookingRequestedMessage
    {
        BookingId = bookingInfo.BookingId,
        EventId = bookingInfo.EventId,
        UserId = bookingInfo.UserId,
        Quantity = bookingInfo.Quantity,
        RequestedAt = DateTimeOffset.UtcNow
    };

    try
    {
        // Gửi yêu cầu đặt vé vào queue booking-requests
        await publisher.PublishAsync(message, cancellationToken);
    }
    catch (Exception)
    {
        // Nếu gửi thất bại, hoàn tác dữ liệu
        lock (stateStore.SyncRoot)
        {
            stateStore.Bookings.TryRemove(
                bookingInfo.BookingId,
                out _
            );

            ticketEvent.AvailableTickets += bookingInfo.Quantity;
        }

        return Results.Problem(
            title: "Không thể gửi yêu cầu đặt vé",
            statusCode: StatusCodes.Status503ServiceUnavailable
        );
    }

    // Trả về kết quả tạo đơn
    return Results.Created(
        $"/api/bookings/{bookingInfo.BookingId}",
        bookingInfo
    );
});

// API lấy thông tin đơn đặt vé
app.MapGet("/api/bookings/{id:guid}", (
    Guid id,
    BookingStateStore stateStore) =>
{
    if (!stateStore.Bookings.TryGetValue(id, out var bookingInfo))
    {
        return Results.NotFound(new
        {
            message = $"Booking with ID {id} not found."
        });
    }

    return Results.Ok(bookingInfo);
});

// API lấy danh sách đơn đặt vé của người dùng
app.MapGet("/api/users/{userId}/bookings", (
    string userId,
    BookingStateStore stateStore) =>
{
    var userBookings = stateStore.Bookings.Values
        .Where(b => b.UserId == userId)
        .ToList();

    return Results.Ok(userBookings);
});

app.Run();
