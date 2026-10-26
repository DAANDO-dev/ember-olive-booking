using Microsoft.AspNetCore.Identity;

namespace EmberOlive.Admin.Services;

/// <summary>
/// The single owner login. The password is never stored, only a salted hash of it
/// ("Owner:PasswordHash" in user-secrets or environment variables).
/// </summary>
public class OwnerAccount(IConfiguration configuration)
{
    private static readonly PasswordHasher<string> Hasher = new();

    public string? Username => configuration["Owner:Username"];
    private string? PasswordHash => configuration["Owner:PasswordHash"];

    public bool IsConfigured => !string.IsNullOrWhiteSpace(Username) && !string.IsNullOrWhiteSpace(PasswordHash);

    public bool Verify(string username, string password)
    {
        if (!IsConfigured)
        {
            return false;
        }

        var sameUser = string.Equals(username.Trim(), Username, StringComparison.OrdinalIgnoreCase);
        // Always check the password, even for a wrong username, so both cases take the same time.
        var result = Hasher.VerifyHashedPassword(Username!, PasswordHash!, password);
        return sameUser && result != PasswordVerificationResult.Failed;
    }

    public static string HashPassword(string username, string password) => Hasher.HashPassword(username, password);
}
