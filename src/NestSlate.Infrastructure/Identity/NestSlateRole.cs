using Microsoft.AspNetCore.Identity;

namespace NestSlate.Infrastructure.Identity;

/// <summary>A platform role (see <see cref="PlatformRoles"/>). Family roles are stored on family membership, not here.</summary>
public sealed class NestSlateRole : IdentityRole<Guid>
{
    /// <summary>For EF Core and Identity.</summary>
    public NestSlateRole() => Id = Guid.CreateVersion7();

    /// <summary>Creates a role with the given name.</summary>
    /// <param name="name">One of <see cref="PlatformRoles"/>.</param>
    public NestSlateRole(string name) : this() => Name = name;
}
