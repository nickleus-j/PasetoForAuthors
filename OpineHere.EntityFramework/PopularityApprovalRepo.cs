using Microsoft.EntityFrameworkCore;
using OpineHere.Data;
using OpineHere.Data.entity;

namespace OpineHere.EntityFramework;

public class PopularityApprovalRepo:EfRepository<PopularityApproval>,IPopularityApprovalRepo
{
    public PopularityApprovalRepo(DbContext context) : base(context)
    {
    }
    private OpineContext context
    {
        get { return Context as OpineContext; }
    }
    public async Task<IEnumerable<PopularityApproval>> GetApproval(string postId)
    {
        return await GetApproval(new Guid(postId));
    }

    public async Task<IEnumerable<PopularityApproval>> GetApproval(Guid postId)
    {
        return await context.PopularityApproval.Where(a=>a.PostId==postId && a.inUse).ToListAsync();
    }

    public async Task<int> GetApprovalScore(Guid postId)
    {
        IEnumerable<PopularityApproval> votes =
            await context.PopularityApproval.Where(a => a.PostId == postId && a.inUse).ToListAsync();
        int score = 0;
        score+=votes.Count(a=>a.IsApproved);
        score-=votes.Count(a=>!a.IsApproved);
        return score;
    }

    public async Task Vote(Guid postId, string userId,bool approved)
    {
        var existing= await context.PopularityApproval
            .SingleOrDefaultAsync(a => a.PostId == postId && a.UserId == userId);
        if (existing != null)
        {
            existing.IsApproved = approved;
            existing.inUse = true;
        }
        else
        {
            PopularityApproval vote = new PopularityApproval(){PostId = postId, UserId = userId, IsApproved = approved, inUse = true};
            context.PopularityApproval.Add(vote);
        }
        await context.SaveChangesAsync();
    }

    public async Task Unvote(Guid postId, string userId)
    {
        var existing= await context.PopularityApproval
            .SingleOrDefaultAsync(a => a.PostId == postId && a.UserId == userId);
        if (existing == null) throw  new InvalidOperationException("Approval/Disapproval was not found");
        existing.inUse = false;
        await context.SaveChangesAsync();
    }

    public async Task<bool> HasUserVoted(Guid postId, string userId)
    {
        try
        {
            bool existing= await context.PopularityApproval
                .AnyAsync(a => a.PostId == postId && a.UserId == userId && a.inUse);
            return existing;
        }
        catch
        {
            return false;
        }
    }
}