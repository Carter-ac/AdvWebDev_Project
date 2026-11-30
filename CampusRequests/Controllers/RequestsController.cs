using Microsoft.AspNetCore.Mvc;

namespace CampusRequests.Controllers;

public class RequestsController : Controller
{
    public IActionResult Create()
    {
        return View();
    }
}