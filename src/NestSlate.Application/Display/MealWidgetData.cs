using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Domain.Dashboards;

namespace NestSlate.Application.Display;

/// <summary>
/// The weekly menu's data: the dinners from a day ago to two weeks ahead, by date. The screen picks the days it shows in
/// its own time zone, so it stays right across midnight without a fetch.
/// </summary>
internal static class MealWidgetData
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Adds the data for the board's menu widgets.</summary>
    /// <param name="db">The write model.</param>
    /// <param name="familyId">The family.</param>
    /// <param name="widgets">The board's widgets.</param>
    /// <param name="result">The data by widget id, added to.</param>
    /// <param name="nowUtc">The current time.</param>
    /// <param name="ct">Cancels the read.</param>
    /// <returns>A task.</returns>
    public static async Task AddAsync(INestSlateDb db, Guid familyId, IReadOnlyList<WidgetPlacement> widgets,
        Dictionary<Guid, WidgetData> result, DateTime nowUtc, CancellationToken ct)
    {
        var menuWidgets = widgets.Where(w => w.Kind == "menu").ToList();
        if (menuWidgets.Count == 0) return;
        var today = DateOnly.FromDateTime(nowUtc);
        var (from, to) = (today.AddDays(-1), today.AddDays(15));
        var meals = await db.Meals.AsNoTracking().Where(m => m.FamilyId == familyId && m.Date >= from && m.Date <= to)
            .OrderBy(m => m.Date).Select(m => new { date = m.Date, text = m.Text }).ToListAsync(ct);
        var data = JsonSerializer.SerializeToElement(new { meals }, Json);
        foreach (var w in menuWidgets) result[w.Id] = new WidgetData("ok", data);
    }
}
