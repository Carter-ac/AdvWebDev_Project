using System.Security.Claims;
using CampusRequests.Data;
using CampusRequests.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusRequests.Controllers;

[Authorize(Roles = "Student")]
public class RequestsController(ApplicationDbContext db) : Controller
{
    public IActionResult Create() => View();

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

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddNote(int id, string text)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var request = await db.MaintenanceRequests
            .FirstOrDefaultAsync(r =>
                r.Id == id &&
                r.SubmitterId == userId);

        if (request == null)
            return RedirectToAction(nameof(Index));

        if (string.IsNullOrWhiteSpace(text) || text.Length > 1500)
        {
            TempData["Error"] =
                "A note must be between 1 and 1500 characters.";

            return RedirectToAction(nameof(Details), new { id });
        }

        db.Notes.Add(new Note
        {
            Text = text.Trim(),
            MaintenanceRequestId = id,
            AuthorId = userId,
            IsResolution = false
        });

        await db.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> EditNote(
        int id, int noteId, string? text)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var note = await db.Notes.FirstOrDefaultAsync(n =>
            n.Id == noteId &&
            n.MaintenanceRequestId == id &&
            n.AuthorId == userId &&
            !n.IsResolution &&
            n.MaintenanceRequest!.SubmitterId == userId);

        if (note == null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(text) || text.Length > 1500)
        {
            TempData["Error"] =
                "A note must be between 1 and 1500 characters.";

            return RedirectToAction(nameof(Details), new { id });
        }

        note.Text = text.Trim();

        await db.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteNote(int id, int noteId)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var note = await db.Notes.FirstOrDefaultAsync(n =>
            n.Id == noteId &&
            n.MaintenanceRequestId == id &&
            n.AuthorId == userId &&
            !n.IsResolution &&
            n.MaintenanceRequest!.SubmitterId == userId);

        if (note == null)
            return NotFound();

        db.Notes.Remove(note);

        await db.SaveChangesAsync();

        return RedirectToAction(nameof(Details), new { id });
    }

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