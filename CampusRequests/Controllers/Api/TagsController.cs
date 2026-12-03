using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CampusRequests.Data;
using Microsoft.AspNetCore.Authorization;
using CampusRequests.Models;

namespace CampusRequests.Controllers.Api;
[ApiController]
[Route("api/[controller]")]
public class TagsController : ControllerBase
{
    private readonly ApplicationDbContext _context;
    public TagsController(ApplicationDbContext context)
    {
        _context = context;
    }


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

    //Will only get 1 tag via ID.
    [HttpGet("{id}")]
    public async Task<IActionResult> GetTag(int id)
    {
        var tag = await _context.Tags.FindAsync(id);

        if (tag == null)
            return NotFound();

        return Ok(tag);
    }

    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(Tag tag)
    {
        _context.Tags.Add(tag);
        await _context.SaveChangesAsync();

        return Ok(tag);
    }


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