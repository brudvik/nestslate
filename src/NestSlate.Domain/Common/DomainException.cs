namespace NestSlate.Domain.Common;

/// <summary>
/// A business rule was broken, for example removing a family's last administrator. Carries a translation key
/// (<c>family.last_admin</c>) that the API returns as <c>400 { "code": … }</c>; never display text.
/// </summary>
/// <param name="code">The translation key describing the broken rule.</param>
public sealed class DomainException(string code) : Exception($"Business rule broken: {code}")
{
    /// <summary>The translation key, for example <c>invitation.expired</c>.</summary>
    public string Code { get; } = code;
}
