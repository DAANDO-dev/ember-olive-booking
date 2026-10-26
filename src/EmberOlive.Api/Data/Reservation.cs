using EmberOlive.Shared;

namespace EmberOlive.Api.Data;

/// <summary>One row in the Reservations table.</summary>
public class Reservation
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public DateOnly Date { get; set; }
    public string Time { get; set; } = "";
    public int Guests { get; set; }
    public string? Notes { get; set; }
    public ReservationStatus Status { get; set; } = ReservationStatus.Pending;
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public ReservationDto ToDto() =>
        new(Id, Name, Email, Date, Time, Guests, Notes, Status, CreatedAtUtc);
}
