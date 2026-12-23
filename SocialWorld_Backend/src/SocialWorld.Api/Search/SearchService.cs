using Microsoft.EntityFrameworkCore;
using SocialWorld.Api.Follows;
using SocialWorld.Api.Posts;
using SocialWorld.Infrastructure.Persistence;
using SocialWorld.Infrastructure.Persistence.Posts;
using SocialWorld.Infrastructure.Persistence.Profiles;

namespace SocialWorld.Api.Search;

public sealed class SearchService(SocialWorldDbContext db, SearchPaging paging)
{
    // Basic identity is discoverable for private accounts; their posts and tag counts never enter discovery.
    public async Task<SearchPage?> SearchAsync(Guid viewer, SearchInput input, FollowCursor? cursor, int take, CancellationToken ct)
    {
        if (!await ActiveAsync(viewer, ct)) return null;
        var canonical = input.Canonical;
        var collection = "search:" + input.Type;
        if (input.Type == "users")
        {
            var query = db.Users.AsNoTracking().Where(user => !user.IsSuspended
                && !db.UserBlocks.Any(block => (block.BlockerId == viewer && block.BlockedId == user.Id)
                    || (block.BlockedId == viewer && block.BlockerId == user.Id))
                && (user.NormalizedUserName!.StartsWith(canonical)
                    || EF.Functions.Collate(user.DisplayName, "Latin1_General_100_CI_AS_SC").Contains(canonical)));
            if (cursor is { } position)
                query = query.Where(user => user.CreatedAtUtc < position.CreatedAtUtc
                    || user.CreatedAtUtc == position.CreatedAtUtc && user.Id.CompareTo(position.Id) < 0);
            var rows = await query.OrderByDescending(user => user.CreatedAtUtc).ThenByDescending(user => user.Id).Take(take + 1)
                .Select(user => new
                {
                    user.Id, user.CreatedAtUtc, Username = user.UserName!, user.DisplayName,
                    IsPrivate = db.UserSettings.Any(settings => settings.UserId == user.Id && settings.IsPrivate),
                    Avatar = db.UserProfiles.Where(profile => profile.UserId == user.Id && profile.AvatarAsset != null
                            && profile.AvatarAsset.ProcessingStatus == MediaProcessingStatus.Finalized)
                        .Select(profile => profile.AvatarAssetId).FirstOrDefault()
                }).ToListAsync(ct);
            var more = rows.Count > take;
            if (more) rows.RemoveAt(rows.Count - 1);
            var next = more ? paging.Encode(new FollowCursor(rows[^1].CreatedAtUtc, rows[^1].Id), collection, canonical, viewer, take) : null;
            return new SearchPage(input.Type, input.Text, rows.Select(row => new SearchUserView(row.Id, row.Username,
                row.DisplayName, !row.IsPrivate && row.Avatar is Guid avatar ? $"/api/media/{avatar:D}" : null, row.IsPrivate)).ToArray(), [], [], next, more);
        }
        var posts = PublicPosts(viewer);
        if (input.Type == "hashtags")
        {
            var query = db.Hashtags.AsNoTracking().Where(tag => tag.NormalizedName.StartsWith(canonical)
                && db.PostHashtags.Any(link => link.HashtagId == tag.Id && posts.Any(post => post.Id == link.PostId)));
            if (cursor is { } position)
                query = query.Where(tag => tag.CreatedAtUtc < position.CreatedAtUtc
                    || tag.CreatedAtUtc == position.CreatedAtUtc && tag.Id.CompareTo(position.Id) < 0);
            var rows = await query.OrderByDescending(tag => tag.CreatedAtUtc).ThenByDescending(tag => tag.Id).Take(take + 1)
                .Select(tag => new { tag.Id, tag.CreatedAtUtc, tag.Name,
                    Count = db.PostHashtags.Count(link => link.HashtagId == tag.Id && posts.Any(post => post.Id == link.PostId)) })
                .ToListAsync(ct);
            var more = rows.Count > take;
            if (more) rows.RemoveAt(rows.Count - 1);
            var next = more ? paging.Encode(new FollowCursor(rows[^1].CreatedAtUtc, rows[^1].Id), collection, canonical, viewer, take) : null;
            return new SearchPage(input.Type, input.Text, [], rows.Select(row => new HashtagView(row.Name, row.Count)).ToArray(), [], next, more);
        }
        var matches = posts.Where(post => post.Caption != null
                && EF.Functions.Collate(post.Caption, "Latin1_General_100_CI_AS_SC").Contains(canonical)
            || post.Hashtags.Any(link => link.Hashtag.NormalizedName.StartsWith(canonical)));
        var page = await PostPageAsync(matches, viewer, cursor, take, collection, canonical, ct);
        return new SearchPage(input.Type, input.Text, [], [], page.Items, page.NextCursor, page.HasMore);
    }

    public async Task<FollowPage<PostView>?> HashtagAsync(Guid viewer, string canonical, FollowCursor? cursor, int take, CancellationToken ct)
    {
        if (!await ActiveAsync(viewer, ct)) return null;
        var query = PublicPosts(viewer).Where(post => post.Hashtags.Any(link => link.Hashtag.NormalizedName == canonical));
        return await PostPageAsync(query, viewer, cursor, take, "hashtag-posts", canonical, ct);
    }

    private IQueryable<Post> PublicPosts(Guid viewer) => db.PublicDiscoveryPosts(viewer);

    private Task<bool> ActiveAsync(Guid viewer, CancellationToken ct) =>
        db.Users.AnyAsync(user => user.Id == viewer && !user.IsSuspended, ct);

    private async Task<FollowPage<PostView>> PostPageAsync(IQueryable<Post> query, Guid viewer, FollowCursor? cursor,
        int take, string collection, string canonical, CancellationToken ct)
    {
        if (cursor is { } position)
            query = query.Where(post => post.CreatedAtUtc < position.CreatedAtUtc
                || post.CreatedAtUtc == position.CreatedAtUtc && post.Id.CompareTo(position.Id) < 0);
        var rows = await PostProjection.ReadAsync(db, query.OrderByDescending(post => post.CreatedAtUtc)
            .ThenByDescending(post => post.Id).Take(take + 1), viewer, ct);
        var more = rows.Count > take;
        if (more) rows.RemoveAt(rows.Count - 1);
        var next = more ? paging.Encode(new FollowCursor(rows[^1].CreatedAtUtc, rows[^1].Id), collection, canonical, viewer, take) : null;
        return new FollowPage<PostView>(rows, next, more);
    }
}
