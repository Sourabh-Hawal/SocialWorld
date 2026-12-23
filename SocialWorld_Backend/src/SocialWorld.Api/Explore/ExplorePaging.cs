using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using SocialWorld.Api.Follows;

namespace SocialWorld.Api.Explore;

public sealed class ExplorePaging(IDataProtectionProvider provider)
{
    private IDataProtector Protector(Guid viewer, int take) =>
        provider.CreateProtector(
            "SocialWorld.Explore.v1",
            "explore:posts",
            viewer.ToString("D"),
            take.ToString(CultureInfo.InvariantCulture));

    public string Encode(ExploreCursor position, Guid viewer, int take) =>
        Protector(viewer, take).Protect(position.Encode());

    public bool TryRead(
        string? text,
        int? limit,
        Guid viewer,
        out ExploreCursor? position,
        out int take,
        out IReadOnlyDictionary<string, string[]> errors)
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
                    var raw = Protector(viewer, take).Unprotect(text);
                    if (ExploreCursor.TryDecode(raw, out var decoded))
                    {
                        position = decoded;
                        valid = true;
                    }
                }
                catch (Exception exception) when (exception is CryptographicException or FormatException)
                {
                }
            }

            if (!valid)
                problems["cursor"] = ["This cursor is invalid for Explore, this account or this limit. Start again from the first page."];
        }

        errors = problems;
        return problems.Count == 0;
    }
}
