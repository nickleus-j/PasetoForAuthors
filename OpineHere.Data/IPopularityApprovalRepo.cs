using OpineHere.Data.entity;

namespace OpineHere.Data;

public interface IPopularityApprovalRepo:IRepository<PopularityApproval>
{
    Task<IEnumerable<PopularityApproval>> GetApproval(string postId);
    Task<IEnumerable<PopularityApproval>> GetApproval(Guid postId);
    Task<int> GetApprovalScore(Guid postId);
    Task Vote(Guid postId, string userId, bool approved);
    Task Unvote(Guid postId, string userId);
    Task<bool> HasUserVoted(Guid postId, string userId);
}