using System;
using System.Collections.Generic;
using System.Text;


namespace Booking.Contracts.Messages;

public class BookingProcessedMessage
{
    public Guid BookingId { get; set; }
    public bool Success { get; set; }
    public string Status { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public DateTimeOffset ProcessedAt { get; set; }
}

