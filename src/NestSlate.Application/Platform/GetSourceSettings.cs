using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;

namespace NestSlate.Application.Platform;

/// <summary>The platform's source settings.</summary>
/// <param name="MetContact">The MET contact, or <c>null</c> while weather is off.</param>
/// <param name="EnturClientName">The Entur client name, or <c>null</c> while transit is off.</param>
/// <param name="Power">The rates for strømstøtte and Norgespris.</param>
/// <param name="WasteKeySet">Whether a Min Renovasjon key is set; the key itself never leaves the server.</param>
public sealed record SourceSettingsView(string? MetContact, string? EnturClientName, PowerRates Power, bool WasteKeySet = false);

/// <summary>The rates for strømstøtte and Norgespris, NOK per kWh without VAT; the defaults until set.</summary>
/// <param name="SupportThresholdNok">Strømstøtte threshold.</param>
/// <param name="SupportPercent">Share above the threshold the state pays, 0–100.</param>
/// <param name="NorgesprisNok">Norgespris.</param>
public sealed record PowerRates(decimal SupportThresholdNok, int SupportPercent, decimal NorgesprisNok)
{
    /// <summary>The rates in stored settings, or the defaults when nothing is stored.</summary>
    /// <param name="s">The settings, or <c>null</c>.</param>
    /// <returns>The rates.</returns>
    public static PowerRates Of(Domain.Platform.SourceSettings? s) => s is null
        ? new(Domain.Platform.SourceSettings.DefaultSupportThresholdNok, Domain.Platform.SourceSettings.DefaultSupportPercent,
            Domain.Platform.SourceSettings.DefaultNorgesprisNok)
        : new(s.SupportThresholdNok, s.SupportPercent, s.NorgesprisNok);
}

/// <summary>Reads the platform's source settings (NestSlate Admin and the workers).</summary>
public sealed record GetSourceSettings : IQuery<SourceSettingsView>;

/// <summary>Handles <see cref="GetSourceSettings"/>.</summary>
/// <param name="db">The write model.</param>
internal sealed class GetSourceSettingsHandler(INestSlateDb db) : IQueryHandler<GetSourceSettings, SourceSettingsView>
{
    /// <inheritdoc />
    public async Task<SourceSettingsView> Handle(GetSourceSettings query, CancellationToken ct)
    {
        var s = await db.SourceSettings.AsNoTracking().SingleOrDefaultAsync(ct);
        return new(s?.MetContact, s?.EnturClientName, PowerRates.Of(s), s?.WasteKeyProtected is not null);
    }
}
