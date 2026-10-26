using System.Threading.RateLimiting;
using EmberOlive.Admin;
using EmberOlive.Admin.Components;
using EmberOlive.Admin.Services;
using Microsoft.AspNetCore.Authentication.Cookies;

// "dotnet run -- set-owner-password" lets the owner choose a password without starting the website.
if (args.FirstOrDefault() == "set-owner-password")
{
    SetOwnerPasswordCommand.Run();
    return;
}

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// Owner login with a cookie. Not logged in → sent to /login.
builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/login";
        options.Cookie.Name = "EmberOlive.Admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Strict;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.ExpireTimeSpan = TimeSpan.FromHours(8);
        options.SlidingExpiration = true;
    });
builder.Services.AddAuthorization();
builder.Services.AddCascadingAuthenticationState();
builder.Services.AddSingleton<OwnerAccount>();

// At most 5 login attempts per minute from one address, to stop password guessing.
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy(AccountEndpoints.LoginRateLimit, http =>
        RateLimitPartition.GetFixedWindowLimiter(
            http.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1) }));
});

// The address of EmberOlive.Api comes from appsettings.json ("BookingApi:BaseUrl"),
// the secret key from user-secrets ("BookingApi:AdminKey").
builder.Services.AddHttpClient<BookingApiClient>(client =>
{
    client.BaseAddress = new Uri(builder.Configuration["BookingApi:BaseUrl"]
        ?? throw new InvalidOperationException("Set BookingApi:BaseUrl in appsettings.json."));
    client.DefaultRequestHeaders.Add(BookingApiClient.AdminKeyHeader, builder.Configuration["BookingApi:AdminKey"] ?? "");
});

var app = builder.Build();

// Configure the HTTP request pipeline.
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error", createScopeForErrors: true);
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
app.UseStatusCodePagesWithReExecute("/not-found", createScopeForStatusCodePages: true);
app.UseHttpsRedirection();

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.UseAntiforgery();

app.MapStaticAssets();
app.MapAccountEndpoints();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
