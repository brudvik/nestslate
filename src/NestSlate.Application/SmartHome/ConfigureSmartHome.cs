using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Common;
using NestSlate.Domain.SmartHome;

namespace NestSlate.Application.SmartHome;

/// <summary>
/// Connects a family to Homey or Home Assistant, or changes the connection. Family administrators only. The system is
/// asked once before anything is saved, so a wrong address or key is told at once and never stored.
/// </summary>
/// <param name="FamilyId">The family.</param>
/// <param name="Provider">The system.</param>
/// <param name="BaseUrl">Where it answers.</param>
/// <param name="Token">The key; <c>null</c> keeps the one saved (when only the address changes).</param>
/// <param name="ActorId">The administrator.</param>
public sealed record ConfigureSmartHome(Guid FamilyId, SmartHomeProvider Provider, string BaseUrl, string? Token, Guid ActorId) : ICommand;

internal sealed class ConfigureSmartHomeHandler(INestSlateDb db, ISmartHomeGateway gateway, ISecretProtector protector, IClock clock)
    : ICommandHandler<ConfigureSmartHome>
{
    public async Task Handle(ConfigureSmartHome command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        if (!Enum.IsDefined(command.Provider)) throw new DomainException("smarthome.invalid_provider");
        var url = SmartHomeConnection.NormalizeUrl(command.BaseUrl);
        var existing = await db.SmartHomeConnections.SingleOrDefaultAsync(c => c.FamilyId == command.FamilyId && c.Provider == command.Provider, ct);
        var token = string.IsNullOrWhiteSpace(command.Token)
            ? existing is null ? throw new DomainException("smarthome.token_required") : protector.Unprotect(SmartHomeAccess.Purpose, existing.TokenProtected)
            : command.Token.Trim();
        try
        {
            await gateway.EntitiesAsync(new SmartHomeTarget(existing?.Id ?? Guid.Empty, command.Provider, url, token), fresh: true, ct);
        }
        catch (SmartHomeException e)
        {
            throw new DomainException(e.Code);
        }
        var sealedToken = protector.Protect(SmartHomeAccess.Purpose, token);
        if (existing is null)
            db.SmartHomeConnections.Add(new SmartHomeConnection(command.FamilyId, command.Provider, url, sealedToken, command.ActorId, clock.UtcNow));
        else
            existing.Update(url, sealedToken, command.ActorId, clock.UtcNow);
        await db.SaveChangesAsync(ct);
    }
}
