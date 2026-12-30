using Microsoft.AspNetCore.Mvc;
using OpineHere.Data;
using OpineHere.mvc.Mapping;

namespace OpineHere.mvc.Controllers;

public class PopularityApprovalController : Controller
{
    private IDataUnitOfWork UnitOfWork;
    public PopularityApprovalController(IDataUnitOfWork unitOfWork)
    {
        this.UnitOfWork = unitOfWork;
    }
    [PasetoAuthorize]
    [HttpPost]
    //[ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve([FromQuery]Guid postId,[FromQuery]bool approved=true)
    {
        var UserId = HttpContext.Items["UserId"].ToString();
        if (ModelState.IsValid && UserId != null)
        {
            await UnitOfWork.PopularityApprovalRepo.Vote(postId, UserId,approved);
            await UnitOfWork.CompleteAsync();
            return Json(new { redirectUrl = Url.Action("leer", "Write",new { id = postId.ToString() }) });
        }
        return BadRequest(ModelState);
    }
    [PasetoAuthorize]
    [HttpGet]
    //[ValidateAntiForgeryToken]
    public async Task<IActionResult> HasVoted([FromQuery]Guid postId)
    {
        var UserId = HttpContext.Items["UserId"].ToString();
        if (ModelState.IsValid && UserId != null)
        {
            bool result=await UnitOfWork.PopularityApprovalRepo.HasUserVoted(postId, UserId);
            return Json(new { voted = result});
        }
        return BadRequest(ModelState);
    }
}