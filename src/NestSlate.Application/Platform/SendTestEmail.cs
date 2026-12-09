using NestSlate.Application.Abstractions;

namespace NestSlate.Application.Platform;

/// <summary>Sends a test message through the configured e-mail server, so the site administrator can check the settings.</summary>
/// <param name="To">Where to send the test message.</param>
/// <param name="Subject">Subject line, in the administrator's language.</param>
/// <param name="Body">Plain-text body, in the administrator's language.</param>
public sealed record SendTestEmail(string To, string Subject, string Body) : ICommand;

/// <summary>Handles <see cref="SendTestEmail"/>.</summary>
/// <param name="email">Sends the message.</param>
internal sealed class SendTestEmailHandler(IEmailSender email) : ICommandHandler<SendTestEmail>
{
    /// <inheritdoc />
    public Task Handle(SendTestEmail command, CancellationToken ct) =>
        email.SendAsync(new EmailMessage(command.To, command.Subject, command.Body), ct);
}
