using System.Security.Cryptography;
using System.Text;

namespace EmberOlive.Api;

/// <summary>
/// Only lets a request through when it carries the secret admin key in the "X-Admin-Key" header.
/// The Blazor admin sends this key from the server, so it never reaches a visitor's browser.
/// </summary>
public class AdminKeyFilter(IConfiguration configuration) : IEndpointFilter
{
    public const string HeaderName = "X-Admin-Key";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var expected = configuration["AdminApiKey"];
        if (string.IsNullOrEmpty(expected))
        {
            // Fail closed: without a configured key, nobody can read or change bookings.
            return Results.Problem("AdminApiKey is not configured on the API.", statusCode: StatusCodes.Status503ServiceUnavailable);
        }

        var provided = context.HttpContext.Request.Headers[HeaderName].ToString();
        if (!CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(provided), Encoding.UTF8.GetBytes(expected)))
        {
            return Results.Unauthorized();
        }

        return await next(context);
    }
}
