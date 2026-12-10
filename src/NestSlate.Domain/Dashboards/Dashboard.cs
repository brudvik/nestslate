using System.Text.Json;
using NestSlate.Domain.Common;

namespace NestSlate.Domain.Dashboards;

/// <summary>
/// A family board built in NestSlate Studio: a name and widgets placed in a 12×8 grid that fills the screen. Displays
/// in the family show one board each. The whole layout is replaced at once when Studio saves, so every save is
/// checked as a whole: inside the grid, no overlaps (widgets on exactly the same cells are a stack, at most
/// <see cref="WidgetCatalog.MaxStack"/>, in priority order), known kinds, minimum sizes.
/// </summary>
public sealed class Dashboard : AggregateRoot
{
    /// <summary>Longest board name.</summary>
    public const int MaxNameLength = 80;

    private List<WidgetPlacement> _widgets = [];

    /// <summary>For EF Core materialisation only.</summary>
    private Dashboard() { }

    /// <summary>Creates an empty board.</summary>
    /// <param name="id">The board id (UUIDv7, chosen by the caller).</param>
    /// <param name="familyId">The family that owns it.</param>
    /// <param name="name">Its name, for example «Kitchen».</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    public Dashboard(Guid id, Guid familyId, string name, DateTime nowUtc)
    {
        Id = id;
        FamilyId = familyId;
        Name = ValidName(name);
        CreatedAtUtc = nowUtc;
        UpdatedAtUtc = nowUtc;
    }

    /// <summary>The family that owns the board.</summary>
    public Guid FamilyId { get; private set; }

    /// <summary>The board's name.</summary>
    public string Name { get; private set; } = "";

    /// <summary>When it was created, in UTC.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>When it was last saved, in UTC; displays use it to notice a new layout.</summary>
    public DateTime UpdatedAtUtc { get; private set; }

    /// <summary>The widgets, in drawing order.</summary>
    public IReadOnlyList<WidgetPlacement> Widgets => _widgets;

    /// <summary>Replaces name and layout in one go, after checking the whole layout.</summary>
    /// <param name="name">The new name.</param>
    /// <param name="widgets">The new layout.</param>
    /// <param name="nowUtc">The current time in UTC.</param>
    /// <exception cref="DomainException">
    /// <c>dashboard.name_required</c>, <c>dashboard.name_too_long</c>, <c>dashboard.too_many_widgets</c>,
    /// <c>dashboard.unknown_widget</c>, <c>dashboard.outside_grid</c>, <c>dashboard.too_small</c>,
    /// <c>dashboard.overlap</c>, <c>dashboard.stack_too_big</c>, <c>dashboard.duplicate_widget</c> or <c>dashboard.invalid_settings</c>.
    /// </exception>
    public void Save(string name, IReadOnlyList<WidgetPlacement> widgets, DateTime nowUtc)
    {
        var validName = ValidName(name);
        if (widgets.Count > WidgetCatalog.MaxWidgets) throw new DomainException("dashboard.too_many_widgets");
        if (widgets.Select(w => w.Id).Distinct().Count() != widgets.Count) throw new DomainException("dashboard.duplicate_widget");
        for (var i = 0; i < widgets.Count; i++)
        {
            Check(widgets[i]);
            for (var j = 0; j < i; j++)
            {
                if (widgets[i].Overlaps(widgets[j]) && !widgets[i].SameCells(widgets[j])) throw new DomainException("dashboard.overlap");
            }
            if (widgets.Count(w => w.SameCells(widgets[i])) > WidgetCatalog.MaxStack) throw new DomainException("dashboard.stack_too_big");
        }
        Name = validName;
        _widgets = [.. widgets];
        UpdatedAtUtc = nowUtc;
    }

    private static void Check(WidgetPlacement w)
    {
        var size = WidgetCatalog.SizeOf(w.Kind) ?? throw new DomainException("dashboard.unknown_widget");
        if (w.X < 0 || w.Y < 0 || w.Width < 1 || w.Height < 1
            || w.X + w.Width > WidgetCatalog.Columns || w.Y + w.Height > WidgetCatalog.Rows)
        {
            throw new DomainException("dashboard.outside_grid");
        }
        if (w.Width < size.MinWidth || w.Height < size.MinHeight) throw new DomainException("dashboard.too_small");
        if (!IsJsonObject(w.Settings)) throw new DomainException("dashboard.invalid_settings");
    }

    private static bool IsJsonObject(string settings)
    {
        if (settings is null || settings.Length > WidgetCatalog.MaxSettingsLength) return false;
        try
        {
            using var doc = JsonDocument.Parse(settings);
            return doc.RootElement.ValueKind == JsonValueKind.Object;
        }
        catch (JsonException)
        {
            return false;
        }
    }

    private static string ValidName(string name)
    {
        var trimmed = (name ?? "").Trim();
        if (trimmed.Length == 0) throw new DomainException("dashboard.name_required");
        return trimmed.Length <= MaxNameLength ? trimmed : throw new DomainException("dashboard.name_too_long");
    }
}
