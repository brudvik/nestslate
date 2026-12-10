using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Dashboards;
using NestSlate.Domain.Lists;

namespace NestSlate.Application.Display;

/// <summary>
/// What the shopping and task widgets show of a family list: for shopping, what is left to buy; for tasks, each
/// member's progress and next task («Emma 3/5 › Vacuum»), with tasks for anyone as their own group. Screens only
/// show lists; items are ticked off in the portal.
/// </summary>
internal static class ListWidgetData
{
    /// <summary>Items a shopping widget gets at most; a tile shows as many as fit.</summary>
    public const int MaxShoppingItems = 40;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Adds the data for the board's shopping and task widgets.</summary>
    /// <param name="db">The write model.</param>
    /// <param name="names">Members' names by user id, read once when needed.</param>
    /// <param name="familyId">The family.</param>
    /// <param name="widgets">The board's widgets.</param>
    /// <param name="result">The data by widget id, added to.</param>
    /// <param name="nowUtc">The current time, for this week's stars.</param>
    /// <param name="ct">Cancels the read.</param>
    /// <returns>A task.</returns>
    public static async Task AddAsync(INestSlateDb db, Func<Task<Dictionary<Guid, string>>> names, Guid familyId,
        IReadOnlyList<WidgetPlacement> widgets, Dictionary<Guid, WidgetData> result, DateTime nowUtc, CancellationToken ct)
    {
        var listWidgets = widgets.Where(w => w.Kind is "shopping" or "tasks").ToList();
        if (listWidgets.Count == 0) return;
        Dictionary<Guid, int>? stars = null;
        async Task<Dictionary<Guid, int>> Stars() => stars ??= await StarsThisWeekAsync(db, familyId, nowUtc, ct);
        var wanted = listWidgets.Select(ListIdOf).OfType<Guid>().Distinct().ToList();
        // A list id from another family is simply not found here, so a widget never shows another family's list.
        var lists = await db.FamilyLists.AsNoTracking().Include(l => l.Items)
            .Where(l => l.FamilyId == familyId && wanted.Contains(l.Id)).ToDictionaryAsync(l => l.Id, ct);
        foreach (var w in listWidgets)
        {
            var kind = w.Kind == "shopping" ? ListKind.Shopping : ListKind.Tasks;
            if (ListIdOf(w) is not { } id || !lists.TryGetValue(id, out var list) || list.Kind != kind)
            {
                result[w.Id] = new WidgetData("no_list");
                continue;
            }
            var data = kind == ListKind.Shopping ? Shopping(list) : Tasks(list, await names(), await Stars());
            result[w.Id] = new WidgetData("ok", JsonSerializer.SerializeToElement(data, Json));
        }
    }

    /// <summary>The list chosen in a widget's settings.</summary>
    /// <param name="widget">The widget.</param>
    /// <returns>The list id, or <c>null</c>.</returns>
    public static Guid? ListIdOf(WidgetPlacement widget)
    {
        using var doc = JsonDocument.Parse(widget.Settings);
        return doc.RootElement.TryGetProperty("listId", out var v) && v.ValueKind == JsonValueKind.String && Guid.TryParse(v.GetString(), out var id)
            ? id : null;
    }

    private static IEnumerable<ListItem> Ordered(FamilyList list) => list.Items.OrderBy(i => i.CreatedAtUtc).ThenBy(i => i.Id);

    private static object Shopping(FamilyList list)
    {
        var left = Ordered(list).Where(i => !i.Done).ToList();
        return new { name = list.Name, remaining = left.Count, total = list.Items.Count, items = left.Take(MaxShoppingItems).Select(i => i.Text) };
    }

    /// <summary>Stars each member earned since Monday, in the family's time zone.</summary>
    /// <param name="db">The database.</param>
    /// <param name="familyId">The family.</param>
    /// <param name="nowUtc">The current time.</param>
    /// <param name="ct">Cancellation.</param>
    /// <returns>Stars by member.</returns>
    public static async Task<Dictionary<Guid, int>> StarsThisWeekAsync(INestSlateDb db, Guid familyId, DateTime nowUtc, CancellationToken ct)
    {
        var zoneId = await db.Families.Where(f => f.Id == familyId).Select(f => f.TimeZone).SingleOrDefaultAsync(ct);
        var zone = zoneId is not null && TimeZoneInfo.TryFindSystemTimeZoneById(zoneId, out var z) ? z : TimeZoneInfo.Utc;
        var since = StarAward.WeekStartUtc(nowUtc, zone);
        return await db.StarAwards.AsNoTracking().Where(a => a.FamilyId == familyId && a.AwardedAtUtc >= since)
            .GroupBy(a => a.MemberId).Select(g => new { g.Key, Count = g.Count() }).ToDictionaryAsync(x => x.Key, x => x.Count, ct);
    }

    private static object Tasks(FamilyList list, Dictionary<Guid, string> names, Dictionary<Guid, int> stars)
    {
        // Tasks of someone who has left the family count as anyone's.
        var groups = Ordered(list).GroupBy(i => i.AssigneeId is { } a && names.ContainsKey(a) ? a : (Guid?)null)
            .Select(g => new
            {
                name = g.Key is { } id ? names[id] : null,
                done = g.Count(i => i.Done),
                total = g.Count(),
                next = g.FirstOrDefault(i => !i.Done)?.Text,
                stars = g.Key is { } who ? stars.GetValueOrDefault(who) : (int?)null,
            })
            .OrderBy(g => g.name is null).ThenBy(g => g.name, StringComparer.CurrentCulture);
        return new { name = list.Name, people = groups };
    }
}
