namespace NestSlate.Application.Abstractions;

/// <summary>The actor may not do this, for example a member trying to invite. The API answers <c>403 access.denied</c>.</summary>
public sealed class AccessDeniedException() : Exception("Access denied.");

/// <summary>
/// The thing does not exist, or the actor may not know that it exists (another family's data). The API answers
/// <c>404</c> with the translation key.
/// </summary>
/// <param name="code">Translation key, for example <c>family.not_found</c>.</param>
public sealed class NotFoundException(string code) : Exception($"Not found: {code}")
{
    /// <summary>The translation key.</summary>
    public string Code { get; } = code;
}
