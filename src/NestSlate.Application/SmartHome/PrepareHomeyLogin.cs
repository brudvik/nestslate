using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.SmartHome;

namespace NestSlate.Application.SmartHome;

/// <summary>
/// Checks what a family administrator entered before signing in to Athom for a Homey without local API keys, and
/// gives the address to send them to. Nothing is saved: that happens when the sign-in comes back.
/// </summary>
/// <param name="FamilyId">The family.</param>
/// <param name="BaseUrl">The Homey's address on the home network.</param>
/// <param name="ClientId">The API client made in Homey Developer Tools.</param>
/// <param name="RedirectUri">The callback registered on that client.</param>
/// <param name="State">The value that must come back with the code.</param>
/// <param name="ActorId">The administrator.</param>
public sealed record PrepareHomeyLogin(Guid FamilyId, string BaseUrl, string ClientId, string RedirectUri, string State, Guid ActorId) : IQuery<string>;

internal sealed class PrepareHomeyLoginHandler(INestSlateDb db, ISmartHomeGateway gateway) : IQueryHandler<PrepareHomeyLogin, string>
{
    public async Task<string> Handle(PrepareHomeyLogin query, CancellationToken ct)
    {
        await db.ForAdminAsync(query.FamilyId, query.ActorId, ct);
        SmartHomeConnection.NormalizeUrl(query.BaseUrl);
        HomeyLoginInput.Check(query.ClientId, query.RedirectUri);
        return gateway.HomeyLoginUrl(query.ClientId.Trim(), query.RedirectUri, query.State);
    }
}
