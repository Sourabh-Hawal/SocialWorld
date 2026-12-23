namespace SocialWorld.Application.Common.Email;

/// <summary>Application boundary for account messages; implementations must not leak message secrets to logs.</summary>
public interface IEmailSender
{
    Task SendAsync(EmailMessage message, CancellationToken cancellationToken);
}

public sealed record EmailMessage(string To, string Subject, string TextBody);
