using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Occasions;
using NestSlate.Domain.Dashboards;

namespace NestSlate.Application.Display;

/// <summary>
/// The data for widgets that show what the family itself writes in the portal (messages, occasions, lists), read straight from the
/// database rather than from fetched snapshots, with members' names from the people directory.
/// </summary>
internal static class FamilyWidgetData
{
    /// <summary>Messages a screen shows at most; a tile shows as many as fit.</summary>
    public const int MaxMessages = 8;

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    /// <summary>Adds the data for the board's family widgets.</summary>
    /// <param name="db">The write model.</param>
    /// <param name="people">Members' names.</param>
    /// <param name="familyId">The family.</param>
    /// <param name="widgets">The board's widgets.</param>
    /// <param name="result">The data by widget id, added to.</param>
    /// <param name="nowUtc">The current time, for messages that have passed.</param>
    /// <param name="ct">Cancels the read.</param>
    /// <returns>A task.</returns>
    public static async Task AddAsync(INestSlateDb db, IPeopleDirectory people, Guid familyId, IReadOnlyList<WidgetPlacement> widgets,
        Dictionary<Guid, WidgetData> result, DateTime nowUtc, CancellationToken ct)
    {
        Dictionary<Guid, string>? known = null;
        async Task<Dictionary<Guid, string>> Names() =>
            known ??= (await people.FamilyMembersAsync(familyId, ct)).ToDictionary(m => m.UserId, m => m.DisplayName);
        await AddOccasionsAsync(db, familyId, widgets, result, ct);
        await AddPhotosAsync(db, familyId, widgets, result, ct);
        await MealWidgetData.AddAsync(db, familyId, widgets, result, nowUtc, ct);
        await ListWidgetData.AddAsync(db, Names, familyId, widgets, result, nowUtc, ct);
        var messageWidgets = widgets.Where(w => w.Kind == "messages").ToList();
        if (messageWidgets.Count == 0) return;
        var names = await Names();
        var cutoff = Domain.Messages.FamilyMessage.KeepCutoff(nowUtc);
        var messages = await db.FamilyMessages.AsNoTracking().Where(m => m.FamilyId == familyId && (m.ExpiresAtUtc == null || m.ExpiresAtUtc >= cutoff))
            .OrderByDescending(m => m.PostedAtUtc).Take(MaxMessages).ToListAsync(ct);
        var data = JsonSerializer.SerializeToElement(new
        {
            messages = messages.Select(m => new { text = m.Text, author = m.Via ?? names.GetValueOrDefault(m.AuthorId), postedAtUtc = m.PostedAtUtc, expiresAtUtc = m.ExpiresAtUtc }),
        }, Json);
        foreach (var w in messageWidgets) result[w.Id] = new WidgetData("ok", data);
    }

    /// <summary>
    /// Every birthday and countdown, as stored: the screen works out which come next in its own time zone, so the data
    /// stays right across midnight without a fetch.
    /// </summary>
    private static async Task AddOccasionsAsync(INestSlateDb db, Guid familyId, IReadOnlyList<WidgetPlacement> widgets,
        Dictionary<Guid, WidgetData> result, CancellationToken ct)
    {
        var occasionWidgets = widgets.Where(w => w.Kind == "occasions").ToList();
        if (occasionWidgets.Count == 0) return;
        var occasions = await ListOccasionsHandler.ListAsync(db, familyId, ct);
        var data = JsonSerializer.SerializeToElement(new
        {
            occasions = occasions.Select(o => new { name = o.Name, kind = o.Kind == Domain.Occasions.OccasionKind.Birthday ? "birthday" : "countdown", month = o.Month, day = o.Day, year = o.Year }),
        }, Json);
        foreach (var w in occasionWidgets) result[w.Id] = new WidgetData("ok", data);
    }

    // The photo widget gets the ids and sizes only; the display fetches each picture when it is its turn.
    private static async Task AddPhotosAsync(INestSlateDb db, Guid familyId, IReadOnlyList<WidgetPlacement> widgets,
        Dictionary<Guid, WidgetData> result, CancellationToken ct)
    {
        var photoWidgets = widgets.Where(w => w.Kind == "photos").ToList();
        if (photoWidgets.Count == 0) return;
        var photos = await db.FamilyPhotos.AsNoTracking().Where(p => p.FamilyId == familyId).OrderBy(p => p.UploadedAtUtc)
            .Select(p => new { id = p.Id, width = p.Width, height = p.Height }).ToListAsync(ct);
        var data = JsonSerializer.SerializeToElement(new { photos }, Json);
        foreach (var w in photoWidgets) result[w.Id] = new WidgetData("ok", data);
    }
}
