using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Common;

namespace NestSlate.Application.Meals;

/// <summary>A planned dinner.</summary>
/// <param name="Date">The day.</param>
/// <param name="Text">The dinner.</param>
public sealed record MealView(DateOnly Date, string Text);

/// <summary>The dinners planned from one day to another, at most 62 days. Any member.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="From">The first day.</param>
/// <param name="To">The last day.</param>
/// <param name="ActorId">The member.</param>
public sealed record ListMeals(Guid FamilyId, DateOnly From, DateOnly To, Guid ActorId) : IQuery<IReadOnlyList<MealView>>;

internal sealed class ListMealsHandler(INestSlateDb db) : IQueryHandler<ListMeals, IReadOnlyList<MealView>>
{
    private const int MaxDays = 62;

    public async Task<IReadOnlyList<MealView>> Handle(ListMeals query, CancellationToken ct)
    {
        await db.ForMemberAsync(query.FamilyId, query.ActorId, ct);
        if (query.To < query.From || query.To.DayNumber - query.From.DayNumber > MaxDays) throw new DomainException("meal.invalid_range");
        return await db.Meals.AsNoTracking().Where(m => m.FamilyId == query.FamilyId && m.Date >= query.From && m.Date <= query.To)
            .OrderBy(m => m.Date).Select(m => new MealView(m.Date, m.Text)).ToListAsync(ct);
    }
}
