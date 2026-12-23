using System.Security.Cryptography;
using Microsoft.AspNetCore.DataProtection;
using SocialWorld.Api.Follows;

namespace SocialWorld.Api.Moderation;

public sealed class ReportPaging(IDataProtectionProvider provider)
{
    private IDataProtector Protector(Guid viewer, int take, byte? status) => provider.CreateProtector(
        "SocialWorld.Moderation.Reports.v1", viewer.ToString("D"), take.ToString(System.Globalization.CultureInfo.InvariantCulture), status?.ToString() ?? "all");

    public string Encode(FollowCursor cursor, Guid viewer, int take, byte? status) => Protector(viewer, take, status).Protect(cursor.Encode());

    public bool TryRead(string? text, int? limit, Guid viewer, byte? status, out FollowCursor? cursor, out int take, out IReadOnlyDictionary<string, string[]> errors)
    {
        cursor = null;
        take = limit ?? FollowPaging.DefaultLimit;
        var problems = new Dictionary<string, string[]>(StringComparer.Ordinal);
        if (take is < 1 or > FollowPaging.MaxLimit) problems["limit"] = [$"Use a limit from 1 to {FollowPaging.MaxLimit}."];
        if (text is not null)
        {
            var valid = false;
            if (problems.Count == 0 && text.Length <= 1024)
            {
                try
                {
                    var raw = Protector(viewer, take, status).Unprotect(text);
                    valid = FollowCursor.TryDecode(raw, out var decoded) && decoded.Id != Guid.Empty;
                    if (valid) cursor = decoded;
                }
                catch (Exception exception) when (exception is CryptographicException or FormatException) { }
            }
            if (!valid) problems["cursor"] = ["This cursor is invalid for this moderator, status filter or limit."];
        }
        errors = problems;
        return problems.Count == 0;
    }
}
