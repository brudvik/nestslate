using System.Security.Cryptography;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace NestSlate.Infrastructure.Identity;

/// <summary>
/// First-run setup. While no site administrator with a passkey exists, one can be created in the browser. From this
/// machine or the local network that needs nothing more during the first hour (see <see cref="SetupAccess"/>); otherwise
/// the setup code is required. The code is random, made at start-up and written to a file on the server and to the log,
/// so a stranger who finds the site first cannot take it over. Once a site administrator exists, setup is closed for
/// good; <c>reset.ps1</c> reopens it.
/// </summary>
/// <param name="time">The clock; the system clock when omitted.</param>
public sealed class SetupState(TimeProvider? time = null)
{
    private const string Alphabet = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789"; // no 0/O, 1/I

    /// <summary>When this process started, which is when the no-code window for the local network begins.</summary>
    public DateTime StartedAtUtc { get; } = (time ?? TimeProvider.System).GetUtcNow().UtcDateTime;

    /// <summary>The one-time setup code for this process, for example <c>K7Q4-MX2P</c>.</summary>
    public string Code { get; } = NewCode();

    /// <summary>Whether setup is still open: no site administrator has a registered passkey.</summary>
    /// <param name="users">The account store.</param>
    /// <param name="ct">Cancels the check.</param>
    /// <returns><c>true</c> until the first site administrator is created.</returns>
    public static async Task<bool> IsOpenAsync(UserManager<NestSlateUser> users, CancellationToken ct = default)
    {
        foreach (var admin in await users.GetUsersInRoleAsync(PlatformRoles.SiteAdmin))
        {
            ct.ThrowIfCancellationRequested();
            if ((await users.GetPasskeysAsync(admin)).Count > 0) return false;
        }
        return true;
    }

    /// <summary>Compares a submitted code with <see cref="Code"/> in constant time, ignoring case, spaces and dashes.</summary>
    /// <param name="submitted">The code the person typed.</param>
    /// <returns><c>true</c> when it matches.</returns>
    public bool Matches(string? submitted)
    {
        static byte[] Norm(string s) => System.Text.Encoding.ASCII.GetBytes(
            new string(s.ToUpperInvariant().Where(char.IsLetterOrDigit).ToArray()));
        return submitted is not null && CryptographicOperations.FixedTimeEquals(Norm(submitted), Norm(Code));
    }

    private static string NewCode()
    {
        var chars = Enumerable.Range(0, 8).Select(_ => Alphabet[RandomNumberGenerator.GetInt32(Alphabet.Length)]).ToArray();
        return $"{new string(chars, 0, 4)}-{new string(chars, 4, 4)}";
    }
}

/// <summary>Removes every site administrator so first-run setup opens again. Used by <c>reset.ps1</c>.</summary>
public static class SiteAdminReset
{
    /// <summary>Deletes all site administrator accounts with their passkeys.</summary>
    /// <param name="users">The account store.</param>
    /// <param name="ct">Cancels the reset.</param>
    /// <returns>The e-mail addresses of the removed accounts.</returns>
    public static async Task<IReadOnlyList<string>> RunAsync(UserManager<NestSlateUser> users, CancellationToken ct = default)
    {
        var removed = new List<string>();
        foreach (var admin in await users.GetUsersInRoleAsync(PlatformRoles.SiteAdmin))
        {
            ct.ThrowIfCancellationRequested();
            var result = await users.DeleteAsync(admin);
            if (!result.Succeeded) throw new InvalidOperationException(string.Join("; ", result.Errors.Select(e => e.Description)));
            removed.Add(admin.Email ?? admin.Id.ToString());
        }
        return removed;
    }

    /// <summary>Creates the platform roles if they are missing.</summary>
    /// <param name="roles">The role store.</param>
    public static async Task EnsureRolesAsync(RoleManager<NestSlateRole> roles)
    {
        foreach (var name in PlatformRoles.All)
        {
            if (!await roles.RoleExistsAsync(name)) await roles.CreateAsync(new NestSlateRole(name));
        }
    }

    /// <summary>Counts site administrators, for the reset script's confirmation.</summary>
    /// <param name="db">The database.</param>
    /// <param name="ct">Cancels the count.</param>
    /// <returns>The number of site administrators.</returns>
    public static Task<int> CountAsync(Persistence.NestSlateDbContext db, CancellationToken ct = default) =>
        (from ur in db.UserRoles join r in db.Roles on ur.RoleId equals r.Id where r.Name == PlatformRoles.SiteAdmin select ur).CountAsync(ct);
}
