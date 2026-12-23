using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using SocialWorld.Api.Follows;

namespace SocialWorld.Api.Engagement;

/// <summary>Cursors cannot move between accounts, resources, collections or page sizes.</summary>
public sealed class EngagementPaging(IDataProtectionProvider provider)
{
    private IDataProtector Protector(string collection, Guid resource, Guid? viewer, int take) =>
        provider.CreateProtector("SocialWorld.Engagement.v1", collection, resource.ToString("D"), viewer?.ToString("D") ?? "anonymous", take.ToString(System.Globalization.CultureInfo.InvariantCulture));

    public string Encode(FollowCursor position, string collection, Guid resource, Guid? viewer, int take) =>
        Protector(collection, resource, viewer, take).Protect(position.Encode());

    public bool TryRead(string? text, int? limit, string collection, Guid resource, Guid? viewer,
        out FollowCursor? position, out int take, out IReadOnlyDictionary<string, string[]> errors)
    {
        position = null;
        var validLimit = FollowPaging.TryRead(null, limit, out _, out take, out var bounds);
        var problems = bounds.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        if (text is not null)
        {
            var valid = false;
            if (validLimit && !string.IsNullOrWhiteSpace(text) && text.Length <= 512)
            {
                try
                {
                    var raw = Protector(collection, resource, viewer, take).Unprotect(text);
                    if (FollowCursor.TryDecode(raw, out var decoded) && decoded.Id != Guid.Empty)
                    {
                        position = decoded;
                        valid = true;
                    }
                }
                catch (Exception exception) when (exception is CryptographicException or FormatException) { }
            }
            if (!valid)
                problems["cursor"] = ["This cursor is invalid for this collection, account or limit. Start again from the first page."];
        }
        errors = problems;
        return problems.Count == 0;
    }
}
