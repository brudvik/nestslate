using Microsoft.AspNetCore.DataProtection;
using NestSlate.Application.Abstractions;

namespace NestSlate.Infrastructure.Security;

/// <summary>
/// <see cref="ISecretProtector"/> with ASP.NET Core Data Protection. The keys live outside the database
/// (<c>DataProtection:KeyPath</c>, protected with DPAPI on Windows), so a database copy alone reveals no secrets.
/// </summary>
/// <param name="provider">The Data Protection provider.</param>
internal sealed class DataProtectionSecretProtector(IDataProtectionProvider provider) : ISecretProtector
{
    private const string Root = "NestSlate.Secrets";

    /// <inheritdoc />
    public string Protect(string purpose, string secret) => provider.CreateProtector(Root, purpose).Protect(secret);

    /// <inheritdoc />
    public string Unprotect(string purpose, string protectedSecret) => provider.CreateProtector(Root, purpose).Unprotect(protectedSecret);
}
