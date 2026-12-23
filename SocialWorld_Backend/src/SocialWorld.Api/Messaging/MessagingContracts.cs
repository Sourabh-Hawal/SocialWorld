using System.Text;

namespace SocialWorld.Api.Messaging;

public sealed record DirectConversationRequest(Guid UserId);

public sealed record SendMessageRequest(Guid ClientMessageId, string Body);

public sealed record MessageParticipantView(Guid UserId, string Username, string DisplayName);

public sealed record MessageView(
    Guid Id,
    Guid ConversationId,
    Guid SenderId,
    string SenderUsername,
    string SenderDisplayName,
    Guid ClientMessageId,
    string Body,
    DateTime CreatedAtUtc,
    bool IsRead,
    DateTime? DeletedAtUtc = null);

public sealed record ConversationView(
    Guid Id,
    byte Kind,
    MessageParticipantView? OtherParticipant,
    MessageView? LastMessage,
    int UnreadCount,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc);

public sealed record MessagingPage<T>(IReadOnlyList<T> Items, string? NextCursor, bool HasMore);

public enum MessagingStatus
{
    Ok,
    Unavailable,
    NotFound,
    Self,
    Blocked,
    Invalid,
    Conflict
}

public sealed record MessagingResult<T>(MessagingStatus Status, T? Value = default)
{
    public bool IsOk => Status == MessagingStatus.Ok;
}

public static class MessageRules
{
    public static bool TryBody(string? input, out string body)
    {
        body = input?.Trim() ?? string.Empty;
        if (body.Length is < 1 or > 4000 || string.IsNullOrWhiteSpace(body))
            return false;
        // Reject malformed UTF-16 and C0 controls other than normal whitespace. The API
        // stores plain text; clients render it as text rather than interpreting markup.
        for (var index = 0; index < body.Length; index++)
        {
            var ch = body[index];
            if (char.IsSurrogate(ch))
            {
                if (!char.IsHighSurrogate(ch) || index + 1 >= body.Length || !char.IsLowSurrogate(body[++index]))
                    return false;
                continue;
            }
            if (ch < ' ' && ch is not '\r' and not '\n' and not '\t')
                return false;
        }
        return true;
    }
}
