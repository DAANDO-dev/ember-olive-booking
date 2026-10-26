using System.ComponentModel.DataAnnotations;
using EmberOlive.Api.Data;
using EmberOlive.Shared;
using Microsoft.EntityFrameworkCore;

namespace EmberOlive.Api;

public static class ReservationEndpoints
{
    public static void MapReservationEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/reservations").WithTags("Reservations");

        // Public: guests book from the website.
        group.MapPost("/", CreateAsync);

        // Private: only the admin (with the secret key) can see guests' details or change bookings.
        var admin = group.MapGroup("").AddEndpointFilter<AdminKeyFilter>();
        admin.MapGet("/", ListAsync);
        admin.MapGet("/{id:int}", GetAsync);
        admin.MapPatch("/{id:int}/status", UpdateStatusAsync);
    }

    // POST /api/reservations — the website sends a new booking request.
    private static async Task<IResult> CreateAsync(CreateReservationRequest request, BookingDbContext db)
    {
        var errors = Validate(request);
        if (request.Date < DateOnly.FromDateTime(DateTime.Today))
        {
            errors[nameof(request.Date)] = ["The date cannot be in the past."];
        }
        if (errors.Count > 0)
        {
            return Results.ValidationProblem(errors);
        }

        var reservation = new Reservation
        {
            Name = request.Name.Trim(),
            Email = request.Email.Trim(),
            Date = request.Date,
            Time = request.Time,
            Guests = request.Guests,
            Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim()
        };

        db.Reservations.Add(reservation);
        await db.SaveChangesAsync();

        return Results.Created($"/api/reservations/{reservation.Id}", reservation.ToDto());
    }

    // GET /api/reservations?date=2026-11-01 — list bookings, optionally for one day.
    private static async Task<IResult> ListAsync(DateOnly? date, BookingDbContext db)
    {
        var query = db.Reservations.AsNoTracking();
        if (date is not null)
        {
            query = query.Where(r => r.Date == date);
        }

        var reservations = await query
            .OrderBy(r => r.Date)
            .ThenBy(r => r.Time)
            .ToListAsync();

        return Results.Ok(reservations.Select(r => r.ToDto()));
    }

    // GET /api/reservations/5
    private static async Task<IResult> GetAsync(int id, BookingDbContext db)
    {
        var reservation = await db.Reservations.FindAsync(id);
        return reservation is null ? Results.NotFound() : Results.Ok(reservation.ToDto());
    }

    // PATCH /api/reservations/5/status — the admin confirms or cancels a booking.
    private static async Task<IResult> UpdateStatusAsync(int id, UpdateStatusRequest request, BookingDbContext db)
    {
        var reservation = await db.Reservations.FindAsync(id);
        if (reservation is null)
        {
            return Results.NotFound();
        }

        reservation.Status = request.Status;
        await db.SaveChangesAsync();
        return Results.Ok(reservation.ToDto());
    }

    /// <summary>Checks the [Required], [Range] etc. rules written on CreateReservationRequest.</summary>
    private static Dictionary<string, string[]> Validate(object model)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(model, new ValidationContext(model), results, validateAllProperties: true);

        return results
            .SelectMany(r => r.MemberNames.DefaultIfEmpty("").Select(member => (member, r.ErrorMessage ?? "Invalid value.")))
            .GroupBy(e => e.member, e => e.Item2)
            .ToDictionary(g => g.Key, g => g.ToArray());
    }
}
