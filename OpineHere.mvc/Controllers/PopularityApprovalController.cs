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
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(Guid postId,bool approved=true)
    {
        var UserId = HttpContext.Items["UserId"].ToString();
        if (ModelState.IsValid && UserId != null)
        {
            await UnitOfWork.PopularityApprovalRepo.Vote(postId, UserId,approved);
            await UnitOfWork.CompleteAsync();
            return RedirectToAction("leer", "Write",postId.ToString());
        }
        return BadRequest(ModelState);
    }
}