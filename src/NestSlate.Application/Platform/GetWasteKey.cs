using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;

namespace NestSlate.Application.Platform;

/// <summary>The Min Renovasjon key in clear, for the workers that fetch pickup dates. Never exposed through the API.</summary>
public sealed record GetWasteKey : IQuery<string?>;

/// <summary>Handles <see cref="GetWasteKey"/>.</summary>
/// <param name="db">The database.</param>
/// <param name="secrets">Decrypts the key.</param>
internal sealed class GetWasteKeyHandler(INestSlateDb db, ISecretProtector secrets) : IQueryHandler<GetWasteKey, string?>
{
    /// <inheritdoc />
    public async Task<string?> Handle(GetWasteKey query, CancellationToken ct)
    {
        var protectedKey = await db.SourceSettings.AsNoTracking().Select(s => s.WasteKeyProtected).SingleOrDefaultAsync(ct);
        return protectedKey is null ? null : secrets.Unprotect(SecretPurposes.WasteKey, protectedKey);
    }
}
