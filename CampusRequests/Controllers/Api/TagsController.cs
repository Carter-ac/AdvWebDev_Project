using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CampusRequests.Data;
using Microsoft.AspNetCore.Authorization;
using CampusRequests.Models;

namespace CampusRequests.Controllers.Api;
/// <summary>REST API for tags. Reads are open; writes are Admin only.</summary>
[ApiController]
[Route("api/[controller]")]
public class TagsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    public TagsController(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>Lists all tags.</summary>
    [HttpGet]
    public async Task<IActionResult> GetTags()
    {
         var tags = await _context.Tags.OrderBy(t => t.Name).Select(t => new
            {
                t.Id,
                t.Name
            })
            .ToListAsync();

        return Ok(tags);
    }

    /// <summary>Gets one tag by id.</summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetTag(int id)
    {
        var tag = await _context.Tags.FindAsync(id);

        if (tag == null)
            return NotFound();

        return Ok(tag);
    }

    /// <summary>Creates a tag.</summary>
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(Tag tag)
    {
        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        return Ok(tag);
    }

    /// <summary>Updates a tag.</summary>
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, Tag tag)
    {
        var existing = await _context.Tags.FindAsync(id);
        if (existing == null) return NotFound();
        existing.Name = tag.Name;
        await _context.SaveChangesAsync();
        return NoContent();
    }

    /// <summary>Deletes a tag.</summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var tag = await _context.Tags.FindAsync(id);
        if (tag == null) return NotFound();
        _context.Tags.Remove(tag);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}