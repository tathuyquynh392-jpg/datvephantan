
namespace Booking.Contracts.Messages;

public class BookingConfirmedMessage
{
    public Guid BookingId { get; set; }

    public Guid EventId { get; set; }

    public string UserId { get; set; } = string.Empty;

    public int Quantity { get; set; }

    public DateTimeOffset ConfirmedAt { get; set; }
}
