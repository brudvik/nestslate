using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Display;
using NestSlate.Application.Families;
using NestSlate.Domain.Common;
using NestSlate.Domain.Meals;

namespace NestSlate.Application.Meals;

/// <summary>
/// Plans, changes or clears the dinner for one day. Any member may; empty text clears the day. Screens showing the
/// weekly menu are told at once.
/// </summary>
/// <param name="FamilyId">The family.</param>
/// <param name="Date">The day.</param>
/// <param name="Text">The dinner, or empty to clear.</param>
/// <param name="ActorId">The member.</param>
public sealed record SetMeal(Guid FamilyId, DateOnly Date, string? Text, Guid ActorId) : ICommand;

internal sealed class SetMealHandler(INestSlateDb db, IClock clock, IDisplayNotifier displays) : ICommandHandler<SetMeal>
{
    public async Task Handle(SetMeal command, CancellationToken ct)
    {
        await db.ForMemberAsync(command.FamilyId, command.ActorId, ct);
        var now = clock.UtcNow;
        if (!Meal.InWindow(command.Date, now)) throw new DomainException("meal.invalid_date");
        var meal = await db.Meals.SingleOrDefaultAsync(m => m.FamilyId == command.FamilyId && m.Date == command.Date, ct);
        if (string.IsNullOrWhiteSpace(command.Text))
        {
            if (meal is null) return;
            db.Meals.Remove(meal);
        }
        else if (meal is null) db.Meals.Add(new Meal(Guid.CreateVersion7(), command.FamilyId, command.Date, command.Text, command.ActorId, now));
        else meal.Change(command.Text, command.ActorId, now);
        await db.SaveChangesAsync(ct);
        // Old weeks are not shown anywhere; planning is a good moment to clear them out.
        var cutoff = DateOnly.FromDateTime(now).AddDays(-Meal.KeptDays);
        await db.Meals.Where(m => m.FamilyId == command.FamilyId && m.Date < cutoff).ExecuteDeleteAsync(ct);
        await displays.FamilyContentChangedAsync(db, command.FamilyId, ct);
    }
}
