using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using SocialWorld.Api.Follows;

namespace SocialWorld.Api.Search;

public sealed class SearchPaging(IDataProtectionProvider provider)
{
    private IDataProtector Protector(string collection, string canonical, Guid viewer, int take) =>
        provider.CreateProtector("SocialWorld.Discovery.v1", collection, canonical, viewer.ToString("D"), take.ToString(CultureInfo.InvariantCulture));

    public string Encode(FollowCursor position, string collection, string canonical, Guid viewer, int take) =>
        Protector(collection, canonical, viewer, take).Protect(position.Encode());

    public bool TryRead(string? text, int? limit, string collection, string canonical, Guid viewer,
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
                    var raw = Protector(collection, canonical, viewer, take).Unprotect(text);
                    if (FollowCursor.TryDecode(raw, out var decoded) && decoded.Id != Guid.Empty)
                    {
                        position = decoded;
                        valid = true;
                    }
                }
                catch (Exception exception) when (exception is CryptographicException or FormatException) { }
            }
            if (!valid)
                problems["cursor"] = ["This cursor is invalid for this search, account or limit. Start again from the first page."];
        }
        errors = problems;
        return problems.Count == 0;
    }
}
