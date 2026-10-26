using System.Security.Claims;
using EmberOlive.Admin.Services;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace EmberOlive.Admin;

public static class AccountEndpoints
{
    public const string LoginRateLimit = "login";

    public static void MapAccountEndpoints(this IEndpointRouteBuilder app)
    {
        // The login page posts its form here. Antiforgery is checked automatically for form posts.
        app.MapPost("/account/login", async (
                [FromForm] string username,
                [FromForm] string password,
                [FromForm] string? returnUrl,
                OwnerAccount owner,
                HttpContext http) =>
            {
                if (!owner.Verify(username, password))
                {
                    return Results.LocalRedirect("/login?error=1");
                }

                var identity = new ClaimsIdentity(
                    [new Claim(ClaimTypes.Name, owner.Username!), new Claim(ClaimTypes.Role, "Owner")],
                    CookieAuthenticationDefaults.AuthenticationScheme);

                await http.SignInAsync(
                    CookieAuthenticationDefaults.AuthenticationScheme,
                    new ClaimsPrincipal(identity),
                    new AuthenticationProperties { IsPersistent = false });

                // Only allow going back to a page inside this site.
                return Results.LocalRedirect(IsLocal(returnUrl) ? returnUrl! : "/");
            })
            .RequireRateLimiting(LoginRateLimit);

        app.MapPost("/account/logout", async (HttpContext http, IAntiforgery antiforgery) =>
        {
            // This endpoint reads no form fields, so check the antiforgery token ourselves.
            if (!await antiforgery.IsRequestValidAsync(http))
            {
                return Results.BadRequest();
            }

            await http.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            return Results.LocalRedirect("/login?loggedOut=1");
        });
    }

    private static bool IsLocal(string? url) =>
        !string.IsNullOrEmpty(url) && url.StartsWith('/') && !url.StartsWith("//") && !url.StartsWith("/\\");
}
