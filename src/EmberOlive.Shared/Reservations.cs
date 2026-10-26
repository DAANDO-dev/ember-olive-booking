using System.ComponentModel.DataAnnotations;

namespace EmberOlive.Shared;

/// <summary>Where a reservation is in its life: new, accepted by the restaurant, or cancelled.</summary>
public enum ReservationStatus
{
    Pending,
    Confirmed,
    Cancelled
}

/// <summary>What the website sends when a guest asks for a table.</summary>
public record CreateReservationRequest
{
    [Required, StringLength(80, MinimumLength = 2)]
    public string Name { get; init; } = "";

    [Required, EmailAddress, StringLength(120)]
    public string Email { get; init; } = "";

    [Required]
    public DateOnly Date { get; init; }

    /// <summary>Time slot, for example "19:30".</summary>
    [Required, RegularExpression(@"^([01]\d|2[0-3]):[0-5]\d$", ErrorMessage = "Time must look like 19:30.")]
    public string Time { get; init; } = "";

    [Range(1, 8, ErrorMessage = "Online bookings are for 1 to 8 guests.")]
    public int Guests { get; init; } = 2;

    [StringLength(500)]
    public string? Notes { get; init; }
}

/// <summary>What the admin sends to confirm or cancel a reservation.</summary>
public record UpdateStatusRequest(ReservationStatus Status);

/// <summary>A reservation as the API returns it.</summary>
public record ReservationDto(
    int Id,
    string Name,
    string Email,
    DateOnly Date,
    string Time,
    int Guests,
    string? Notes,
    ReservationStatus Status,
    DateTime CreatedAtUtc);
