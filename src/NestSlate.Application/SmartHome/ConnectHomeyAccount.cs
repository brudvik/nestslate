using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Common;
using NestSlate.Domain.SmartHome;

namespace NestSlate.Application.SmartHome;

/// <summary>
/// Finishes an Athom sign-in for a Homey without local API keys: the code is exchanged, the Homey at the address found
/// on the account, its devices read once, and only then the connection saved with the credential encrypted. Family
/// administrators only, and the same administrator who started the sign-in (the API checks that).
/// </summary>
/// <param name="FamilyId">The family.</param>
/// <param name="BaseUrl">The Homey's address on the home network.</param>
/// <param name="ClientId">The API client.</param>
/// <param name="ClientSecret">Its secret.</param>
/// <param name="Code">The code Athom sent back.</param>
/// <param name="RedirectUri">The callback used.</param>
/// <param name="ActorId">The administrator.</param>
public sealed record ConnectHomeyAccount(Guid FamilyId, string BaseUrl, string ClientId, string ClientSecret, string Code, string RedirectUri,
    Guid ActorId) : ICommand;

internal sealed class ConnectHomeyAccountHandler(INestSlateDb db, ISmartHomeGateway gateway, ISecretProtector protector, IClock clock)
    : ICommandHandler<ConnectHomeyAccount>
{
    public async Task Handle(ConnectHomeyAccount command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        var url = SmartHomeConnection.NormalizeUrl(command.BaseUrl);
        HomeyLoginInput.Check(command.ClientId, command.RedirectUri);
        if (string.IsNullOrWhiteSpace(command.ClientSecret) || command.ClientSecret.Length > HomeyLoginInput.MaxLength
            || string.IsNullOrWhiteSpace(command.Code)) throw new DomainException("smarthome.invalid_client");
        string credential;
        try
        {
            credential = await gateway.HomeySignInAsync(command.ClientId.Trim(), command.ClientSecret.Trim(), command.Code, command.RedirectUri, url, ct);
            await gateway.EntitiesAsync(new SmartHomeTarget(Guid.Empty, SmartHomeProvider.Homey, url, credential), fresh: true, ct);
        }
        catch (SmartHomeException e)
        {
            throw new DomainException(e.Code);
        }
        var sealedToken = protector.Protect(SmartHomeAccess.Purpose, credential);
        var existing = await db.SmartHomeConnections.SingleOrDefaultAsync(c => c.FamilyId == command.FamilyId && c.Provider == SmartHomeProvider.Homey, ct);
        if (existing is null)
            db.SmartHomeConnections.Add(new SmartHomeConnection(command.FamilyId, SmartHomeProvider.Homey, url, sealedToken, command.ActorId, clock.UtcNow));
        else
            existing.Update(url, sealedToken, command.ActorId, clock.UtcNow);
        await db.SaveChangesAsync(ct);
    }
}
