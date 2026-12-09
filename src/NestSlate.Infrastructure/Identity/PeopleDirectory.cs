using Microsoft.EntityFrameworkCore;
using NestSlate.Application.Abstractions;
using NestSlate.Infrastructure.Persistence;

namespace NestSlate.Infrastructure.Identity;

/// <summary><see cref="IPeopleDirectory"/> over Identity's tables, with joins instead of id lists.</summary>
/// <param name="db">The database.</param>
internal sealed class PeopleDirectory(NestSlateDbContext db) : IPeopleDirectory
{
    /// <inheritdoc />
    public Task<Person?> FindAsync(Guid userId, CancellationToken ct = default) =>
        db.Users.AsNoTracking().Where(u => u.Id == userId)
            .Select(u => new Person(u.Id, u.DisplayName, u.Email ?? ""))
            .SingleOrDefaultAsync(ct);

    /// <inheritdoc />
    public async Task<IReadOnlyList<MemberView>> FamilyMembersAsync(Guid familyId, CancellationToken ct = default)
    {
        var rows = await (
            from m in db.FamilyMembers.AsNoTracking()
            where m.FamilyId == familyId
            join u in db.Users on m.UserId equals u.Id
            select new MemberView(u.Id, u.DisplayName, u.Email ?? "", m.Role, m.JoinedAtUtc))
            .ToListAsync(ct);
        // Sorted here: the server collation is accent-insensitive, so Norwegian letters sort wrongly in SQL.
        return [.. rows.OrderByDescending(r => r.Role).ThenBy(r => r.DisplayName, StringComparer.Create(new("nb-NO"), true))];
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Person>> FamilyAdministratorsAsync(CancellationToken ct = default)
    {
        var rows = await (
            from r in db.Roles
            where r.Name == PlatformRoles.FamilyAdmin
            join ur in db.UserRoles on r.Id equals ur.RoleId
            join u in db.Users on ur.UserId equals u.Id
            select new Person(u.Id, u.DisplayName, u.Email ?? ""))
            .AsNoTracking().ToListAsync(ct);
        return [.. rows.OrderBy(r => r.DisplayName, StringComparer.Create(new("nb-NO"), true))];
    }
}
