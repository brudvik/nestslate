using NestSlate.Domain.Platform;

namespace NestSlate.Domain.Tests;

/// <summary>E-mail server settings: validated, trimmed, and the stored password kept unless replaced.</summary>
public class EmailSettingsTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 8, 0, 0, DateTimeKind.Utc);

    /// <summary>Updating without a new password keeps the stored one.</summary>
    [Fact]
    public void Update_without_password_keeps_the_stored_one()
    {
        var settings = new EmailSettings(Guid.NewGuid(), Now);
        settings.Update(" smtp.example.com ", 587, SmtpSecurity.StartTls, "user", "protected-1", "noreply@example.com", "NestSlate", Guid.NewGuid(), Now);
        settings.Update("smtp.example.com", 465, SmtpSecurity.SslOnConnect, "user", null, "noreply@example.com", "NestSlate", Guid.NewGuid(), Now);

        Assert.Equal("protected-1", settings.PasswordProtected);
        Assert.Equal("smtp.example.com", settings.Host);
        Assert.Equal(465, settings.Port);
    }

    /// <summary>Invalid ports and empty required fields are refused.</summary>
    [Theory]
    [InlineData("", 587, "a@b.no", "N")]
    [InlineData("smtp", 0, "a@b.no", "N")]
    [InlineData("smtp", 70000, "a@b.no", "N")]
    [InlineData("smtp", 587, "", "N")]
    [InlineData("smtp", 587, "a@b.no", " ")]
    public void Invalid_settings_are_refused(string host, int port, string from, string fromName)
    {
        var settings = new EmailSettings(Guid.NewGuid(), Now);
        Assert.ThrowsAny<ArgumentException>(() =>
            settings.Update(host, port, SmtpSecurity.StartTls, "", null, from, fromName, Guid.NewGuid(), Now));
    }
}
