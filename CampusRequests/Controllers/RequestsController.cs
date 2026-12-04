using System.Security.Claims;
using CampusRequests.Data;
using CampusRequests.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusRequests.Controllers;


/// <summary>Student pages: create, list, view and hide requests. Staff and admins are blocked.</summary>
[Authorize(Roles = "Student")]
public class RequestsController(ApplicationDbContext db) : Controller
{
    /// <summary>Shows the new-request form.</summary>
    public IActionResult Create() => View();

    /// <summary>Lists the student's own requests.</summary>
    public async Task<IActionResult> Index()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var requests = await db.MaintenanceRequests
            .Where(r => r.SubmitterId == userId && !r.HiddenBySubmit)
            .Include(r => r.Building)
            .Include(r => r.Category)
            .OrderByDescending(r => r.DateSubmitted)
            .ToListAsync();

        return View(requests);
    }

    /// <summary>Shows one of the student's requests with its notes.</summary>
    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var request = await db.MaintenanceRequests
            .Include(r => r.Building)
            .Include(r => r.Category)
            .Include(r => r.Tags)
            .Include(r => r.Notes.OrderBy(n => n.DateCreated))
            .ThenInclude(n => n.Author)
            .FirstOrDefaultAsync(r =>
                r.Id == id &&
                r.SubmitterId == userId);

        if (request == null)
            return RedirectToAction(nameof(Index));

        return View(request);
    }

    /// <summary>Hides a request from the student's list.</summary>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Hide(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var request = await db.MaintenanceRequests
            .FirstOrDefaultAsync(r =>
                r.Id == id &&
                r.SubmitterId == userId);

        if (request == null)
            return RedirectToAction(nameof(Index));

        if (request.Status != RequestStatus.Completed)
        {
            TempData["Error"] =
                "Only completed requests can be hidden.";

            return RedirectToAction(nameof(Index));
        }

        request.HiddenBySubmit = true;

        await db.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    /// <summary>Blocks Staff and Admin users from this controller.</summary>
    public override void OnActionExecuting(
        Microsoft.AspNetCore.Mvc.Filters.ActionExecutingContext context)
    {
        if (User.IsInRole("Staff") || User.IsInRole("Admin"))
        {
            context.Result = Forbid();
            return;
        }

        base.OnActionExecuting(context);
    }
}