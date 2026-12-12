
using System.Collections.Concurrent;
using Booking.Contracts;

namespace TicketApi.Services;

public class BookingStateStore(List<TicketEvent> events)
{
    // Lưu các đơn đặt vé, cho phép nhiều tiến trình xử lý đồng thời
    public ConcurrentDictionary<Guid, BookingInfo> Bookings { get; } = new();

    // Danh sách sự kiện dùng chung
    public List<TicketEvent> Events { get; } = events;

    // Đồng bộ khi cập nhật số lượng vé
    public object SyncRoot { get; } = new();
}
