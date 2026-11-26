using System.Text.Json.Serialization;
using EmberOlive.Api;
using EmberOlive.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Database: a single SQLite file (bookings.db) next to the app. Easy to start with, no server needed.
builder.Services.AddDbContext<BookingDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Bookings")));

// Allow the restaurant website (a different address) to call this API from the browser.
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? [];
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod()));

// Send and read statuses as words ("Confirmed") instead of numbers (1).
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));

builder.Services.AddOpenApi();

var app = builder.Build();

// Create the database file and table on first start.
using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<BookingDbContext>().Database.EnsureCreated();
}

if (app.Environment.IsDevelopment())
{
    // OpenAPI description at /openapi/v1.json and a clickable Swagger page at /swagger (local development only).
    app.MapOpenApi();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Ember & Olive Booking API");
        options.DocumentTitle = "Ember & Olive Booking API";
    });
}

app.UseCors();

app.MapGet("/", () => "Ember & Olive Booking API is running.");
app.MapReservationEndpoints();

app.Run();
