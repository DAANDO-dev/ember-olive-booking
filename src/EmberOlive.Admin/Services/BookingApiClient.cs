using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EmberOlive.Shared;

namespace EmberOlive.Admin.Services;

/// <summary>Talks to EmberOlive.Api so the Blazor pages don't have to deal with HTTP details.</summary>
public class BookingApiClient(HttpClient http)
{
    /// <summary>Header the API checks before showing or changing bookings.</summary>
    public const string AdminKeyHeader = "X-Admin-Key";

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    public async Task<List<ReservationDto>> GetReservationsAsync(DateOnly? date = null)
    {
        var url = date is null ? "api/reservations" : $"api/reservations?date={date:yyyy-MM-dd}";
        return await http.GetFromJsonAsync<List<ReservationDto>>(url, JsonOptions) ?? [];
    }

    public async Task<ReservationDto?> UpdateStatusAsync(int id, ReservationStatus status)
    {
        var response = await http.PatchAsJsonAsync($"api/reservations/{id}/status", new UpdateStatusRequest(status), JsonOptions);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ReservationDto>(JsonOptions);
    }
}
