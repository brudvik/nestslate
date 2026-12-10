using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Platform;

namespace NestSlate.Application.Platform;

/// <summary>
/// Sets the rates for strømstøtte and Norgespris, which the government changes from year to year. Screens use them for
/// power widgets that show the price after strømstøtte or as Norgespris. Site administrators only (the endpoint checks).
/// </summary>
/// <param name="SupportThresholdNok">Strømstøtte threshold, NOK per kWh without VAT.</param>
/// <param name="SupportPercent">Share of the price above the threshold the state pays, 0–100.</param>
/// <param name="NorgesprisNok">Norgespris, NOK per kWh without VAT.</param>
/// <param name="UpdatedBy">The site administrator.</param>
public sealed record ConfigurePowerRates(decimal SupportThresholdNok, int SupportPercent, decimal NorgesprisNok, Guid UpdatedBy) : ICommand;

/// <summary>Handles <see cref="ConfigurePowerRates"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class ConfigurePowerRatesHandler(INestSlateDb db, IClock clock) : ICommandHandler<ConfigurePowerRates>
{
    /// <inheritdoc />
    public async Task Handle(ConfigurePowerRates command, CancellationToken ct)
    {
        var now = clock.UtcNow;
        var settings = await db.SourceSettings.SingleOrDefaultAsync(ct);
        if (settings is null)
        {
            settings = new SourceSettings(null, null, command.UpdatedBy, now);
            db.SourceSettings.Add(settings);
        }
        settings.SetPowerRates(command.SupportThresholdNok, command.SupportPercent, command.NorgesprisNok, command.UpdatedBy, now);
        await db.SaveChangesAsync(ct);
    }
}
