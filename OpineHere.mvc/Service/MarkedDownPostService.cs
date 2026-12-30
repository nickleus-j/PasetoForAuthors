using OpineHere.Data;
using OpineHere.mvc.Mapping;
using OpineHere.mvc.Models;

namespace OpineHere.mvc.Service;

public class MarkedDownPostService
{
    IDataUnitOfWork unitOfWork;

    public MarkedDownPostService(IDataUnitOfWork unitOfWork)
    {
        this.unitOfWork = unitOfWork;
    }

    public async Task<MarkdownPostDto> GetPostAsync(string id)
    {
        Guid guid = Guid.Parse(id);
        var post= await unitOfWork.MarkdownPostRepo.SingleAsync(p => p.Id == guid);
        var dto= post.ToDto();
        dto.Score = await unitOfWork.PopularityApprovalRepo.GetApprovalScore(guid);
        return dto;
    }

    public async Task<IEnumerable<MarkdownPostDto>> GetPostsAsync(int page=1, int pageSize = 10)
    {
        var posts = await unitOfWork.MarkdownPostRepo.GetPostsByScore(page, pageSize);
        var dto= posts.ToDto();
        foreach (var post in dto)
        {
            post.Score=await unitOfWork.PopularityApprovalRepo.GetApprovalScore(post.Id);
        }
        return dto;
    }

}