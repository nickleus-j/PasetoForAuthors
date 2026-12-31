using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using OpineHere.Data;
using OpineHere.Data.entity;
using OpineHere.mvc.Mapping;
using OpineHere.mvc.Models;
using OpineHere.mvc.Service;

namespace OpineHere.mvc.Controllers;

public class HomeController : Controller
{
    private IDataUnitOfWork UnitOfWork;
    public HomeController(IDataUnitOfWork unitOfWork)
    {
        this.UnitOfWork = unitOfWork;
    }
    public async Task<IActionResult> Index()
    {
        var posts = await UnitOfWork.MarkdownPostRepo.GetFromPageAsync(1, 10, "LastUpdate","desc");
        return View(posts.ToList().ToDto());
    }
    public async Task<IActionResult> ArticlesByPopularity(int page=1, int pageSize = 10)
    {
        MarkedDownPostService markedDownPostService = new MarkedDownPostService(UnitOfWork);
        return View(await markedDownPostService.GetPostsAsync(page, pageSize));
    }
    /// <summary>
    /// Get partial page of articles sorted by popularity
    /// </summary>
    /// <param name="page"></param>
    /// <param name="pageSize"></param>
    /// <returns></returns>
    public async Task<IActionResult> PopPage(int page=1, int pageSize = 100)
    {
        MarkedDownPostService markedDownPostService = new MarkedDownPostService(UnitOfWork);
        var posts = await markedDownPostService.GetPostsAsync(page, pageSize);
        return PartialView(posts);
    }
    public async Task<IActionResult> Articles(int page, int pageSize)
    {
        var posts = await UnitOfWork.MarkdownPostRepo.GetFromPageAsync(page, pageSize, "LastUpdate","desc");
        return PartialView(posts.ToList().ToDto());
    }

    public IActionResult Privacy()
    {
        return View();
    }

    public IActionResult AnnonymousPost()
    {
        return View();
    }
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AnnonymousPost(MarkdownPost post)
    {
        if (String.IsNullOrWhiteSpace(post.PenName))
        {
            post.PenName = "";
        }
        if (ModelState.IsValid)
        {
            post.UserId = null;
            post.LastUpdate = DateTime.UtcNow;
            post.PostDate = DateTime.UtcNow;
            await UnitOfWork.MarkdownPostRepo.AddAsync(post);
            await UnitOfWork.CompleteAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(post);
    }    
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}