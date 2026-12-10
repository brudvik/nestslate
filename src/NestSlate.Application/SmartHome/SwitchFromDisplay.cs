using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;
using NestSlate.Domain.Common;

namespace NestSlate.Application.SmartHome;

/// <summary>
/// Someone at a display switches a light or plug on or off. Allowed only when a family administrator has let the
/// display control the smart home, the entity is on a smart-home widget the display shows, and it is a plain on/off
/// switch or light; locks, alarms and anything else are never changed from a display.
/// </summary>
/// <param name="Token">The display's token.</param>
/// <param name="Ref">The entity, as stored in the widget (<c>homey:…</c> or <c>ha:…</c>).</param>
/// <param name="On">On or off.</param>
public sealed record SwitchFromDisplay(string? Token, string Ref, bool On) : ICommand;

internal sealed class SwitchFromDisplayHandler(INestSlateDb db, ISmartHomeGateway gateway, ISecretProtector protector) : ICommandHandler<SwitchFromDisplay>
{
    public async Task Handle(SwitchFromDisplay command, CancellationToken ct)
    {
        var device = await DisplayDevice.ByTokenAsync(db, command.Token, ct);
        if (!device.AllowControl) throw new AccessDeniedException();
        var shown = (await DisplayDevice.VisibleWidgetsAsync(db, device, ct)).Where(w => w.Kind == "smartHome")
            .SelectMany(SmartHomeAccess.EntitiesOf).ToHashSet(StringComparer.Ordinal);
        if (!shown.Contains(command.Ref) || SmartHomeAccess.Parse(command.Ref) is not { } entity) throw new NotFoundException("smarthome.not_found");
        var targets = await SmartHomeAccess.TargetsAsync(db, protector, device.FamilyId, ct);
        if (!targets.TryGetValue(entity.Provider, out var target)) throw new NotFoundException("smarthome.not_found");
        try
        {
            // Ask the system itself what the entity is, rather than trusting what the screen says it is.
            var known = (await gateway.EntitiesAsync(target, fresh: false, ct)).FirstOrDefault(e => e.Id == entity.Id)
                ?? throw new NotFoundException("smarthome.not_found");
            if (!known.Switchable) throw new AccessDeniedException();
            await gateway.SwitchAsync(target, entity.Id, command.On, ct);
        }
        catch (SmartHomeException e)
        {
            throw new DomainException(e.Code);
        }
    }
}
