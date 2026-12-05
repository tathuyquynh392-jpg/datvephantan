using Booking.Contracts;

namespace TicketApi.GraphQL;

public class EventQuery
{
    // Truy vấn danh sách tất cả sự kiện
    public IEnumerable<TicketEvent> GetEvents(List<TicketEvent> events)
    {
        return events;
    }

    // Truy vấn chi tiết sự kiện theo ID
    public TicketEvent? GetEventById(Guid id, List<TicketEvent> events)
    {
        return events.FirstOrDefault(e => e.Id == id);
    }
}