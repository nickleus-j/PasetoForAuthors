using OpineHere.Data.entity;

namespace OpineHere.Data;

public interface IPopularityApprovalRepo:IRepository<PopularityApproval>
{
    Task<IEnumerable<PopularityApproval>> GetApproval(string postId);
    Task<IEnumerable<PopularityApproval>> GetApproval(Guid postId);
    Task<int> GetApprovalScore(Guid postId);
}