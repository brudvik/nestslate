using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.Dashboards;

namespace NestSlate.Application.Dashboards;

/// <summary>Creates an empty board in a family. Family administrators only.</summary>
/// <param name="DashboardId">The new board (UUIDv7).</param>
/// <param name="FamilyId">The family.</param>
/// <param name="Name">Its name.</param>
/// <param name="ActorId">Who creates it.</param>
public sealed record CreateDashboard(Guid DashboardId, Guid FamilyId, string Name, Guid ActorId) : ICommand;

/// <summary>Handles <see cref="CreateDashboard"/>.</summary>
/// <param name="db">The write model.</param>
/// <param name="clock">The current time.</param>
internal sealed class CreateDashboardHandler(INestSlateDb db, IClock clock) : ICommandHandler<CreateDashboard>
{
    /// <inheritdoc />
    public async Task Handle(CreateDashboard command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        db.Dashboards.Add(new Dashboard(command.DashboardId, command.FamilyId, command.Name, clock.UtcNow));
        await db.SaveChangesAsync(ct);
    }
}
