namespace NestSlate.Infrastructure.Identity;

/// <summary>Platform-wide roles. Everything inside a family is governed by family membership instead.</summary>
public static class PlatformRoles
{
    /// <summary>
    /// The site administrator: created in the first-run setup, signs in with a passkey only, configures the platform
    /// (e-mail server and the like) and creates family administrators. Never sees family content.
    /// </summary>
    public const string SiteAdmin = "SiteAdmin";

    /// <summary>May create families and invite members. Created by the site administrator.</summary>
    public const string FamilyAdmin = "FamilyAdmin";

    /// <summary>All roles, created at start-up if missing.</summary>
    public static readonly IReadOnlyList<string> All = [SiteAdmin, FamilyAdmin];
}
