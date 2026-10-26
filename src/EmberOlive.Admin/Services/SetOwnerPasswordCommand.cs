using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Configuration.UserSecrets;

namespace EmberOlive.Admin.Services;

/// <summary>
/// Asks for the owner's username and password and saves the username + password HASH
/// in this project's user-secrets (outside the project folder, so never in Git).
/// </summary>
public static class SetOwnerPasswordCommand
{
    public static void Run()
    {
        Console.WriteLine("Ember & Olive Admin — set the owner login");
        Console.Write("Username [owner]: ");
        var username = Console.ReadLine()?.Trim();
        if (string.IsNullOrEmpty(username))
        {
            username = "owner";
        }

        var password = ReadPassword("Password (at least 10 characters): ");
        if (password.Length < 10)
        {
            Console.WriteLine("Too short. Nothing was saved.");
            return;
        }
        if (ReadPassword("Repeat password: ") != password)
        {
            Console.WriteLine("The passwords are different. Nothing was saved.");
            return;
        }

        var secretsId = typeof(SetOwnerPasswordCommand).Assembly.GetCustomAttribute<UserSecretsIdAttribute>()?.UserSecretsId
            ?? throw new InvalidOperationException("Run 'dotnet user-secrets init' for EmberOlive.Admin first.");
        var path = PathHelper.GetSecretsPathFromSecretsId(secretsId);
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);

        // Keep any other secrets (like BookingApi:AdminKey) that are already in the file.
        var secrets = File.Exists(path) ? JsonNode.Parse(File.ReadAllText(path))?.AsObject() ?? [] : new JsonObject();
        secrets["Owner:Username"] = username;
        secrets["Owner:PasswordHash"] = OwnerAccount.HashPassword(username, password);
        File.WriteAllText(path, secrets.ToJsonString(new JsonSerializerOptions { WriteIndented = true }));

        Console.WriteLine($"Saved. Log in as '{username}' after restarting the admin.");
    }

    /// <summary>Reads a password and shows * instead of the letters.</summary>
    private static string ReadPassword(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected)
        {
            var line = Console.ReadLine() ?? "";
            Console.WriteLine();
            return line;
        }

        var password = new StringBuilder();
        while (true)
        {
            var key = Console.ReadKey(intercept: true);
            if (key.Key == ConsoleKey.Enter)
            {
                Console.WriteLine();
                return password.ToString();
            }
            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                {
                    password.Length--;
                    Console.Write("\b \b");
                }
            }
            else if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
                Console.Write('*');
            }
        }
    }
}
