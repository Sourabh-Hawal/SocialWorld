using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using SocialWorld.Api.Follows;

namespace SocialWorld.Api.Stories;

public sealed class StoryPaging(IDataProtectionProvider provider)
{
    private IDataProtector Protector(string resource, Guid viewer, int take) => provider.CreateProtector(
        "SocialWorld.Stories.v1", resource, viewer.ToString("D"),
        take.ToString(System.Globalization.CultureInfo.InvariantCulture));

    public string Encode(string resource, FollowCursor position, Guid viewer, int take) =>
        Protector(resource, viewer, take).Protect(position.Encode());

    public bool TryRead(
        string? text, int? limit, string resource, Guid viewer,
        out FollowCursor? position, out int take,
        out IReadOnlyDictionary<string, string[]> errors)
    {
        position = null;
        take = limit ?? FollowPaging.DefaultLimit;
        var problems = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (take is < 1 or > FollowPaging.MaxLimit)
            problems["limit"] = [$"Use a limit from 1 to {FollowPaging.MaxLimit}."];
        if (text is not null)
        {
            var valid = false;
            if (problems.Count == 0 && !string.IsNullOrWhiteSpace(text) && text.Length <= 1024)
            {
                try
                {
                    var raw = Protector(resource, viewer, take).Unprotect(text);
                    if (FollowCursor.TryDecode(raw, out var decoded) && decoded.Id != Guid.Empty)
                    {
                        position = decoded;
                        valid = true;
                    }
                }
                catch (Exception exception) when (exception is CryptographicException or FormatException) { }
            }
            if (!valid)
                problems["cursor"] = ["This cursor is invalid for this story, account or limit. Start again from the first page."];
        }
        errors = problems;
        return problems.Count == 0;
    }
}
