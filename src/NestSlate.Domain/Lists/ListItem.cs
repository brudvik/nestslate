using NestSlate.Domain.Common;

namespace NestSlate.Domain.Lists;

/// <summary>One thing on a family list: something to buy, or a chore that may be someone's. Changed through its list.</summary>
public sealed class ListItem
{
    /// <summary>Longest text.</summary>
    public const int MaxTextLength = 120;

    /// <summary>For EF Core materialisation only.</summary>
    private ListItem() { }

    /// <summary>A new item, not done.</summary>
    /// <exception cref="DomainException"><c>list.item_required</c> or <c>list.item_too_long</c>.</exception>
    internal ListItem(Guid id, Guid listId, string text, Guid? assigneeId, Guid createdBy, DateTime nowUtc)
    {
        var trimmed = (text ?? "").Trim();
        if (trimmed.Length == 0) throw new DomainException("list.item_required");
        if (trimmed.Length > MaxTextLength) throw new DomainException("list.item_too_long");
        Id = id;
        ListId = listId;
        Text = trimmed;
        AssigneeId = assigneeId;
        CreatedBy = createdBy;
        CreatedAtUtc = nowUtc;
    }

    /// <summary>The item.</summary>
    public Guid Id { get; private init; }

    /// <summary>Its list.</summary>
    public Guid ListId { get; private set; }

    /// <summary>What to buy or do.</summary>
    public string Text { get; private set; } = "";

    /// <summary>Whose task it is, or <c>null</c> for anyone (always <c>null</c> on shopping lists).</summary>
    public Guid? AssigneeId { get; private set; }

    /// <summary>Whether it is bought or done.</summary>
    public bool Done { get; private set; }

    /// <summary>When it was ticked off, in UTC.</summary>
    public DateTime? DoneAtUtc { get; private set; }

    /// <summary>Who added it.</summary>
    public Guid CreatedBy { get; private set; }

    /// <summary>When it was added, in UTC; items keep this order.</summary>
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Ticks the item off, or back on.</summary>
    internal void SetDone(bool done, DateTime nowUtc)
    {
        Done = done;
        DoneAtUtc = done ? nowUtc : null;
    }
}
