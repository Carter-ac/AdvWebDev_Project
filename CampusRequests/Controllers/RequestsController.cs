using System.Security.Claims;
using CampusRequests.Data;
using CampusRequests.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusRequests.Controllers;

/// <summary>
/// Student-facing pages: create a request, list your own requests,
/// view details, add notes, and hide completed requests.
/// </summary>
[Authorize]
public class RequestsController(ApplicationDbContext db) : Controller
{
    /// <summary>Shows the request form.</summary>
    public IActionResult Create() => View();

    /// <summary>Lists the logged-in user's non-hidden requests, newest first.</summary>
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

    /// <summary>Shows one request, only if it belongs to the current user.</summary>
    /// <param name="id">The request id.</param>
    public async Task<IActionResult> Details(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var request = await db.MaintenanceRequests
            .Include(r => r.Building)
            .Include(r => r.Category)
            .Include(r => r.Tags)
            .Include(r => r.Notes.OrderBy(n => n.DateCreated)).ThenInclude(n => n.Author)
            .FirstOrDefaultAsync(r => r.Id == id && r.SubmitterId == userId);

        if (request == null) return RedirectToAction(nameof(Index));
        return View(request);
    }

    /// <summary>Adds a user note to one of the current user's requests.</summary>
    /// <param name="id">The request id.</param>
    /// <param name="text">The note text (required, max 1500 chars).</param>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> AddNote(int id, string text)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var request = await db.MaintenanceRequests
            .FirstOrDefaultAsync(r => r.Id == id && r.SubmitterId == userId);
        if (request == null) return RedirectToAction(nameof(Index));

        if (string.IsNullOrWhiteSpace(text) || text.Length > 1500)
        {
            TempData["Error"] = "A note must be between 1 and 1500 characters.";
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

    /// <summary>Hides a completed request from the user's list.</summary>
    /// <param name="id">The request id.</param>
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Hide(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
        var request = await db.MaintenanceRequests
            .FirstOrDefaultAsync(r => r.Id == id && r.SubmitterId == userId);

        if (request == null) return RedirectToAction(nameof(Index));

        if (request.Status != RequestStatus.Completed)
        {
            TempData["Error"] = "Only completed requests can be hidden.";
            return RedirectToAction(nameof(Index));
        }

        request.HiddenBySubmit = true;
        await db.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }
}