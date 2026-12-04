using System.Diagnostics;
using Microsoft.AspNetCore.Mvc;
using CampusRequests.Models;

namespace CampusRequests.Controllers;

/// <summary>Home page.</summary>
public class HomeController : Controller
{
    /// <summary>Shows the home page.</summary>
    public IActionResult Index()
    {
        return View();
    }

    /// <summary>Shows the privacy page.</summary>
    public IActionResult Privacy()
    {
        return View();
    }

    /// <summary>Shows the error page.</summary>
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
