namespace NestSlate.Application.Abstractions;

/// <summary>
/// Sends e-mail through the server the site administrator configured. The only way NestSlate sends e-mail.
/// Implementations never log recipients or message bodies.
/// </summary>
public interface IEmailSender
{
    /// <summary>Whether an e-mail server is configured, so features that need e-mail can be offered.</summary>
    /// <param name="ct">Cancels the check.</param>
    /// <returns><c>true</c> when e-mail can be sent.</returns>
    Task<bool> IsConfiguredAsync(CancellationToken ct = default);

    /// <summary>Sends one message.</summary>
    /// <param name="message">The message to send.</param>
    /// <param name="ct">Cancels the send.</param>
    /// <exception cref="EmailNotConfiguredException">No e-mail server is configured.</exception>
    Task SendAsync(EmailMessage message, CancellationToken ct = default);
}

/// <summary>One outgoing e-mail.</summary>
/// <param name="To">Recipient address.</param>
/// <param name="Subject">Subject line.</param>
/// <param name="TextBody">Plain-text body; always sent.</param>
/// <param name="HtmlBody">Optional HTML body, sent as an alternative to the text.</param>
public sealed record EmailMessage(string To, string Subject, string TextBody, string? HtmlBody = null);

/// <summary>Thrown when e-mail is needed but the site administrator has not configured an e-mail server.</summary>
public sealed class EmailNotConfiguredException() : InvalidOperationException("No e-mail server is configured.");
