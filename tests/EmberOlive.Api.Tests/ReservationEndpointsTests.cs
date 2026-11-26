using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using EmberOlive.Shared;
using Microsoft.AspNetCore.Hosting;

namespace EmberOlive.Api.Tests;

public class ReservationEndpointsTests(BookingApiFactory factory) : IClassFixture<BookingApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private static DateOnly Tomorrow => DateOnly.FromDateTime(DateTime.Today.AddDays(1));

    private static CreateReservationRequest ValidRequest() => new()
    {
        Name = "Ana Peeters",
        Email = "ana@example.com",
        Date = Tomorrow,
        Time = "19:30",
        Guests = 4,
        Notes = "Window table if possible"
    };

    private HttpClient AdminClient()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(AdminKeyFilter.HeaderName, BookingApiFactory.AdminKey);
        return client;
    }

    private async Task<ReservationDto> CreateAsync(CreateReservationRequest request)
    {
        var response = await factory.CreateClient().PostAsJsonAsync("/api/reservations", request, Json);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<ReservationDto>(Json))!;
    }

    private static async Task<string[]> ValidationErrorFieldsAsync(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var problem = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        return problem.RootElement.GetProperty("errors").EnumerateObject().Select(e => e.Name).ToArray();
    }

    // ---------- Public booking endpoint ----------

    [Fact]
    public async Task Valid_booking_is_created_as_pending()
    {
        var created = await CreateAsync(ValidRequest());

        Assert.True(created.Id > 0);
        Assert.Equal(ReservationStatus.Pending, created.Status);
        Assert.Equal(Tomorrow, created.Date);
        Assert.Equal(4, created.Guests);
    }

    [Fact]
    public async Task Booking_text_is_trimmed_and_empty_notes_become_null()
    {
        var created = await CreateAsync(ValidRequest() with { Name = "  Ana Peeters  ", Notes = "   " });

        Assert.Equal("Ana Peeters", created.Name);
        Assert.Null(created.Notes);
    }

    [Fact]
    public async Task Booking_in_the_past_is_rejected()
    {
        var request = ValidRequest() with { Date = DateOnly.FromDateTime(DateTime.Today.AddDays(-1)) };

        var response = await factory.CreateClient().PostAsJsonAsync("/api/reservations", request, Json);

        Assert.Contains("Date", await ValidationErrorFieldsAsync(response));
    }

    [Theory]
    [InlineData("Guests", 0)]
    [InlineData("Guests", 9)]
    public async Task Guest_count_outside_1_to_8_is_rejected(string field, int guests)
    {
        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/reservations", ValidRequest() with { Guests = guests }, Json);

        Assert.Contains(field, await ValidationErrorFieldsAsync(response));
    }

    [Theory]
    [InlineData("7pm")]
    [InlineData("24:00")]
    [InlineData("19:60")]
    [InlineData("")]
    public async Task Time_must_be_HH_mm(string time)
    {
        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/reservations", ValidRequest() with { Time = time }, Json);

        Assert.Contains("Time", await ValidationErrorFieldsAsync(response));
    }

    [Fact]
    public async Task Invalid_email_and_too_short_name_are_both_reported()
    {
        var response = await factory.CreateClient()
            .PostAsJsonAsync("/api/reservations", ValidRequest() with { Email = "not-an-email", Name = "A" }, Json);

        var fields = await ValidationErrorFieldsAsync(response);
        Assert.Contains("Email", fields);
        Assert.Contains("Name", fields);
    }

    // ---------- Admin endpoints (X-Admin-Key) ----------

    [Fact]
    public async Task Admin_list_without_key_is_unauthorized()
    {
        var response = await factory.CreateClient().GetAsync("/api/reservations");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Admin_list_with_wrong_key_is_unauthorized()
    {
        var client = factory.CreateClient();
        client.DefaultRequestHeaders.Add(AdminKeyFilter.HeaderName, "wrong-key");

        var response = await client.GetAsync("/api/reservations");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Admin_endpoints_fail_closed_when_no_key_is_configured()
    {
        using var noKeyFactory = factory.WithWebHostBuilder(builder => builder.UseSetting("AdminApiKey", ""));
        var client = noKeyFactory.CreateClient();
        client.DefaultRequestHeaders.Add(AdminKeyFilter.HeaderName, "");

        var response = await client.GetAsync("/api/reservations");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
    }

    [Fact]
    public async Task Admin_can_list_bookings_for_one_day()
    {
        var day = DateOnly.FromDateTime(DateTime.Today.AddDays(30));
        var created = await CreateAsync(ValidRequest() with { Date = day });

        var list = await AdminClient()
            .GetFromJsonAsync<List<ReservationDto>>($"/api/reservations?date={day:yyyy-MM-dd}", Json);

        Assert.NotNull(list);
        Assert.Contains(list, r => r.Id == created.Id);
        Assert.All(list, r => Assert.Equal(day, r.Date));
    }

    [Fact]
    public async Task Admin_can_confirm_a_booking()
    {
        var created = await CreateAsync(ValidRequest());
        var admin = AdminClient();

        var patch = await admin.PatchAsJsonAsync(
            $"/api/reservations/{created.Id}/status", new UpdateStatusRequest(ReservationStatus.Confirmed), Json);
        Assert.Equal(HttpStatusCode.OK, patch.StatusCode);

        var reloaded = await admin.GetFromJsonAsync<ReservationDto>($"/api/reservations/{created.Id}", Json);
        Assert.Equal(ReservationStatus.Confirmed, reloaded!.Status);
    }

    [Fact]
    public async Task Unknown_booking_returns_404()
    {
        var response = await AdminClient().GetAsync("/api/reservations/999999");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }
}
