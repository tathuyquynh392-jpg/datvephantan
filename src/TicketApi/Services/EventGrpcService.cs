
using Booking.Contracts;
using Grpc.Core;

namespace TicketApi.Services;

public class EventGrpcService : EventService.EventServiceBase
{
    private readonly List<TicketEvent> _events;

    public EventGrpcService(List<TicketEvent> events)
    {
        _events = events;
    }

    // Lấy danh sách tất cả sự kiện
    public override Task<EventListReply> GetEvents(
        EmptyRequest request,
        ServerCallContext context)
    {
        var reply = new EventListReply();

        foreach (var ticketEvent in _events)
        {
            reply.Events.Add(new EventReply
            {
                Id = ticketEvent.Id.ToString(),
                Name = ticketEvent.Name,
                Location = ticketEvent.Location,
                EventDate = ticketEvent.EventDate.ToString("O"),
                Price = (double)ticketEvent.Price,
                AvailableTickets = ticketEvent.AvailableTickets
            });
        }

        return Task.FromResult(reply);
    }

    // Lấy chi tiết sự kiện theo ID
    public override Task<EventReply> GetEventById(
        EventIdRequest request,
        ServerCallContext context)
    {
        var ticketEvent = _events.FirstOrDefault(
            e => e.Id.ToString() == request.Id
        );

        if (ticketEvent == null)
        {
            throw new RpcException(
                new Status(StatusCode.NotFound, "Event not found.")
            );
        }

        var reply = new EventReply
        {
            Id = ticketEvent.Id.ToString(),
            Name = ticketEvent.Name,
            Location = ticketEvent.Location,
            EventDate = ticketEvent.EventDate.ToString("O"),
            Price = (double)ticketEvent.Price,
            AvailableTickets = ticketEvent.AvailableTickets
        };

        return Task.FromResult(reply);
    }
}
