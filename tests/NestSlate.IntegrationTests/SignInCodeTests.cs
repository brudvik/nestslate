using NestSlate.Infrastructure.Identity;

namespace NestSlate.IntegrationTests;

/// <summary>One-time e-mail codes: random six digits, single use, expire, and are discarded after five wrong guesses.</summary>
public sealed class SignInCodeTests
{
    private static readonly DateTime Now = new(2026, 12, 9, 8, 0, 0, DateTimeKind.Utc);

    /// <summary>A correct code signs in once; the second use fails.</summary>
    [Fact]
    public void A_code_works_exactly_once()
    {
        var user = new NestSlateUser();
        var code = SignInCodes.Issue(user, Now);

        Assert.Matches("^[0-9]{6}$", code);
        Assert.True(SignInCodes.Verify(user, code, Now.AddMinutes(1)));
        Assert.False(SignInCodes.Verify(user, code, Now.AddMinutes(2)));
    }

    /// <summary>An expired code is refused and cleared.</summary>
    [Fact]
    public void An_expired_code_is_refused()
    {
        var user = new NestSlateUser();
        var code = SignInCodes.Issue(user, Now);

        Assert.False(SignInCodes.Verify(user, code, Now + SignInCodes.Lifetime + TimeSpan.FromSeconds(1)));
        Assert.Null(user.SignInCodeHash);
    }

    /// <summary>After five wrong guesses even the right code no longer works.</summary>
    [Fact]
    public void Five_wrong_guesses_discard_the_code()
    {
        var user = new NestSlateUser();
        var code = SignInCodes.Issue(user, Now);
        var wrong = code == "000000" ? "111111" : "000000";

        for (var i = 0; i < SignInCodes.MaxAttempts; i++) Assert.False(SignInCodes.Verify(user, wrong, Now));
        Assert.False(SignInCodes.Verify(user, code, Now));
    }

    /// <summary>Only the hash is stored, never the code.</summary>
    [Fact]
    public void Only_a_hash_is_stored()
    {
        var user = new NestSlateUser();
        SignInCodes.Issue(user, Now);
        Assert.Equal(32, user.SignInCodeHash!.Length);
    }
}
