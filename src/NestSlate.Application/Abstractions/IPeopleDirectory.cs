using NestSlate.Domain.Families;

namespace NestSlate.Application.Abstractions;

/// <summary>A person as other members see them: name and e-mail, never anything else from the account.</summary>
/// <param name="UserId">The account.</param>
/// <param name="DisplayName">The name shown in the app.</param>
/// <param name="Email">The e-mail address (the account name).</param>
public sealed record Person(Guid UserId, string DisplayName, string Email);

/// <summary>A family member with their name.</summary>
/// <param name="UserId">The account.</param>
/// <param name="DisplayName">The name shown in the app.</param>
/// <param name="Email">The e-mail address.</param>
/// <param name="Role">The role in the family.</param>
/// <param name="JoinedAtUtc">When the person joined.</param>
public sealed record MemberView(Guid UserId, string DisplayName, string Email, FamilyRole Role, DateTime JoinedAtUtc);

/// <summary>
/// Reads names of accounts, which live in Identity's tables. The application layer cannot reference Identity, so the
/// infrastructure answers these with joins (the MySQL provider cannot translate <c>Contains</c> over id lists).
/// </summary>
public interface IPeopleDirectory
{
    /// <summary>One person.</summary>
    /// <param name="userId">The account.</param>
    /// <param name="ct">Cancels the read.</param>
    /// <returns>The person, or <c>null</c>.</returns>
    Task<Person?> FindAsync(Guid userId, CancellationToken ct = default);

    /// <summary>A family's members with names, administrators first, then by name.</summary>
    /// <param name="familyId">The family.</param>
    /// <param name="ct">Cancels the read.</param>
    /// <returns>The members.</returns>
    Task<IReadOnlyList<MemberView>> FamilyMembersAsync(Guid familyId, CancellationToken ct = default);

    /// <summary>Every account with the platform role FamilyAdmin, by name.</summary>
    /// <param name="ct">Cancels the read.</param>
    /// <returns>The family administrators.</returns>
    Task<IReadOnlyList<Person>> FamilyAdministratorsAsync(CancellationToken ct = default);
}
