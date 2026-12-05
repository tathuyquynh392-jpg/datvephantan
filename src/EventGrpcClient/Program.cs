
using Booking.Contracts;
using Grpc.Net.Client;

// Tạo kết nối đến gRPC Server
using var channel = GrpcChannel.ForAddress("https://localhost:7276");

// Tạo đối tượng Client từ gRPC Service
var client = new EventService.EventServiceClient(channel);

Console.WriteLine("=== EVENT GRPC CLIENT ===");

// 1. Lấy danh sách tất cả sự kiện
Console.WriteLine("\n=== DANH SACH SU KIEN ===");

var eventsReply = await client.GetEventsAsync(new EmptyRequest());

foreach (var item in eventsReply.Events)
{
    Console.WriteLine($"ID: {item.Id}");
    Console.WriteLine($"Ten su kien: {item.Name}");
    Console.WriteLine($"Dia diem: {item.Location}");
    Console.WriteLine($"Ngay to chuc: {item.EventDate}");
    Console.WriteLine($"Gia ve: {item.Price:N0} VND");
    Console.WriteLine($"Ve con lai: {item.AvailableTickets}");
    Console.WriteLine("--------------------------------");
}

// 2. Lấy chi tiết sự kiện đầu tiên
if (eventsReply.Events.Count > 0)
{
    var firstEventId = eventsReply.Events[0].Id;

    Console.WriteLine("\n=== CHI TIET SU KIEN ===");

    var eventReply = await client.GetEventByIdAsync(
        new EventIdRequest
        {
            Id = firstEventId
        }
    );

    Console.WriteLine($"ID: {eventReply.Id}");
    Console.WriteLine($"Ten su kien: {eventReply.Name}");
    Console.WriteLine($"Dia diem: {eventReply.Location}");
    Console.WriteLine($"Ngay to chuc: {eventReply.EventDate}");
    Console.WriteLine($"Gia ve: {eventReply.Price:N0} VND");
    Console.WriteLine($"Ve con lai: {eventReply.AvailableTickets}");
}

Console.WriteLine("\nNhan Enter de ket thuc...");
Console.ReadLine();
