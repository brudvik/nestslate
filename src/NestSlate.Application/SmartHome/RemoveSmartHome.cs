using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Application.Families;
using NestSlate.Domain.SmartHome;

namespace NestSlate.Application.SmartHome;

/// <summary>Removes a family's connection to a system, key and all. Family administrators only.</summary>
/// <param name="FamilyId">The family.</param>
/// <param name="Provider">The system.</param>
/// <param name="ActorId">The administrator.</param>
public sealed record RemoveSmartHome(Guid FamilyId, SmartHomeProvider Provider, Guid ActorId) : ICommand;

internal sealed class RemoveSmartHomeHandler(INestSlateDb db) : ICommandHandler<RemoveSmartHome>
{
    public async Task Handle(RemoveSmartHome command, CancellationToken ct)
    {
        await db.ForAdminAsync(command.FamilyId, command.ActorId, ct);
        await db.SmartHomeConnections.Where(c => c.FamilyId == command.FamilyId && c.Provider == command.Provider).ExecuteDeleteAsync(ct);
    }
}
