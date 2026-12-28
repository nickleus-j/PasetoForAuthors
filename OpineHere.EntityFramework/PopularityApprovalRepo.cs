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
}