using EmberOlive.Admin.Components;
using EmberOlive.Admin.Services;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorComponents()
    .AddInteractiveServerComponents();

// The address of EmberOlive.Api comes from appsettings.json ("BookingApi:BaseUrl").
builder.Services.AddHttpClient<BookingApiClient>(client =>
    client.BaseAddress = new Uri(builder.Configuration["BookingApi:BaseUrl"]
        ?? throw new InvalidOperationException("Set BookingApi:BaseUrl in appsettings.json.")));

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

app.UseAntiforgery();

app.MapStaticAssets();
app.MapRazorComponents<App>()
    .AddInteractiveServerRenderMode();

app.Run();
