using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CampusRequests.Data;
using Microsoft.EntityFrameworkCore;
using CampusRequests.Models;

namespace CampusRequests.Controllers;

/// <summary>Admin pages for managing tags.</summary>
[Authorize(Roles = "Admin")]
public class TagsController : Controller
{
    private readonly ApplicationDbContext _context;

    public TagsController(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>Lists tags.</summary>
    public async Task<IActionResult> Index()
    {
        var tags = await _context.Tags.ToListAsync();
        return View(tags);
    }

    /// <summary>Creates a tag.</summary>
    [HttpPost]
    public async Task<IActionResult> Create(Tag tag)
    {
        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        return RedirectToAction("Index");
    }

    /// <summary>Shows the edit form.</summary>
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var tag = await _context.Tags.FindAsync(id);

        if (tag == null) return NotFound();

        return View(tag);
    }


    /// <summary>Saves tag changes.</summary>
    [HttpPost]
    public async Task<IActionResult> Edit(Tag tag)
    {
        var existing = await _context.Tags.FindAsync(tag.Id);

        if (existing == null) return NotFound();

        existing.Name = tag.Name;

        await _context.SaveChangesAsync();

        return RedirectToAction("Index");
    }

    /// <summary>Deletes a tag.</summary>
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var tag = await _context.Tags.FindAsync(id);

        if (tag == null)
            return NotFound();

        _context.Tags.Remove(tag);
        await _context.SaveChangesAsync();

        TempData["Message"] = "Tag successfully deleted.";

    return RedirectToAction("Index");
    }
}