using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Devices;

namespace NestSlate.Application.Devices;

/// <summary>A connected display in the family's list.</summary>
/// <param name="Id">The device.</param>
/// <param name="Name">Its name.</param>
/// <param name="PairedBy">Who connected it.</param>
/// <param name="PairedAtUtc">When.</param>
/// <param name="LastSeenUtc">Last contact.</param>
/// <param name="CanRevoke">Whether the asker may disconnect it or choose its board: administrators any, members their own.</param>
/// <param name="DashboardId">The board it shows, or <c>null</c>.</param>
/// <param name="Locale">Its own language, or <c>null</c> for the family's.</param>
/// <param name="TimeZone">Its own time zone, or <c>null</c> for the family's.</param>
/// <param name="Night">What it does at night, and when.</param>
/// <param name="Rotation">Boards that take turns with the main board, in order.</param>
/// <param name="RotationSeconds">How long each board in the rotation stays on screen.</param>
/// <param name="SharedSpace">Whether the display stands where guests see it, so private widgets are hidden.</param>
/// <param name="AllowControl">Whether people at the display may switch things in the smart home.</param>
public sealed record DeviceView(Guid Id, string Name, string PairedBy, DateTime PairedAtUtc, DateTime LastSeenUtc, bool CanRevoke,
    Guid? DashboardId, string? Locale, string? TimeZone, NightView Night, IReadOnlyList<Guid> Rotation, int RotationSeconds, bool SharedSpace, bool AllowControl);

/// <summary>A display's night setting.</summary>
/// <param name="Mode">Off, dim or clock.</param>
/// <param name="StartMinute">Night starts, minutes after midnight.</param>
/// <param name="EndMinute">Night ends, minutes after midnight.</param>
public sealed record NightView(NightMode Mode, int StartMinute, int EndMinute);

/// <summary>The family's connected displays, for one of its members.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="ActorId">Who is asking.</param>
public sealed record ListFamilyDevices(Guid FamilyId, Guid ActorId) : IQuery<IReadOnlyList<DeviceView>>;

/// <summary>Handles <see cref="ListFamilyDevices"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="people">Names of who connected each display.</param>
internal sealed class ListFamilyDevicesHandler(INestSlateDb db, IPeopleDirectory people) : IQueryHandler<ListFamilyDevices, IReadOnlyList<DeviceView>>
{
    /// <inheritdoc />
    public async Task<IReadOnlyList<DeviceView>> Handle(ListFamilyDevices query, CancellationToken ct)
    {
        var family = await db.ForMemberAsync(query.FamilyId, query.ActorId, ct);
        var isAdmin = family.IsAdmin(query.ActorId);
        var devices = await db.Devices.AsNoTracking()
            .Where(d => d.FamilyId == query.FamilyId && d.RevokedAtUtc == null)
            .OrderBy(d => d.PairedAtUtc).ToListAsync(ct);
        var names = (await people.FamilyMembersAsync(query.FamilyId, ct)).ToDictionary(m => m.UserId, m => m.DisplayName);
        return devices.Select(d => new DeviceView(d.Id, d.Name, names.GetValueOrDefault(d.PairedBy, "—"), d.PairedAtUtc, d.LastSeenUtc,
            isAdmin || d.PairedBy == query.ActorId, d.DashboardId, d.Locale, d.TimeZone,
            new NightView(d.Night, d.NightStartMinute, d.NightEndMinute), d.Rotation, d.RotationSeconds, d.SharedSpace, d.AllowControl)).ToList();
    }
}
