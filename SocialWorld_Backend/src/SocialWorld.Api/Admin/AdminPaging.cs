using System.Globalization;
using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using SocialWorld.Api.Follows;

namespace SocialWorld.Api.Admin;

public sealed class AdminPaging(IDataProtectionProvider provider)
{
    private IDataProtector Protector(Guid admin, string query, int take) => provider.CreateProtector(
        "SocialWorld.Admin.Users.v1", admin.ToString("D"), query, take.ToString(CultureInfo.InvariantCulture));

    public string Encode(FollowCursor cursor, Guid admin, string query, int take)
        => Protector(admin, query, take).Protect(cursor.Encode());

    public bool TryRead(string? text, int? limit, Guid admin, string query,
        out FollowCursor? cursor, out int take, out IReadOnlyDictionary<string, string[]> errors)
    {
        cursor = null;
        take = limit ?? FollowPaging.DefaultLimit;
        var problems = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (take is < 1 or > FollowPaging.MaxLimit)
            problems["limit"] = [$"Use a limit from 1 to {FollowPaging.MaxLimit}."];
        if (text is not null)
        {
            var valid = false;
            if (problems.Count == 0 && text.Length <= 1024)
            {
                try
                {
                    var raw = Protector(admin, query, take).Unprotect(text);
                    valid = FollowCursor.TryDecode(raw, out var decoded) && decoded.Id != Guid.Empty;
                    if (valid) cursor = decoded;
                }
                catch (Exception exception) when (exception is CryptographicException or FormatException) { }
            }
            if (!valid)
                problems["cursor"] = ["This cursor is invalid for this administrator, query or limit."];
        }
        errors = problems;
        return problems.Count == 0;
    }
}
