using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using BlogEngine.Models;

namespace BlogEngine.Controllers;

public class HomeController : Controller
{
    public IActionResult Index([FromServices] BlogEngine.Repositories.ArticleRepository repository)
    {
        try
        {
            return View(repository.List(latest: true));
        }
        catch (Microsoft.Data.SqlClient.SqlException)
        {
            ViewData["Unavailable"] = true;
            return View(new List<Article>());
        }
    }

    public IActionResult ArticleDetails()
{
    return View();
}

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
