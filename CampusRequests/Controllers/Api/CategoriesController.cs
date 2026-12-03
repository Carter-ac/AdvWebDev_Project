using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CampusRequests.Data;
using Microsoft.AspNetCore.Authorization;
using CampusRequests.Models;

namespace CampusRequests.Controllers.Api;

[ApiController]
[Route("api/[controller]")]

public class CategoriesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public CategoriesController(ApplicationDbContext context)
    {
        _context = context;
    }
    [HttpGet]
    public async Task<IActionResult> GetCategories()
    {
        var categories = await _context.Categories.OrderBy(c => c.Name).Select(c => new
        {
            c.Id,
            c.Name
        })
        .ToListAsync();

        return Ok(categories);
    }


    //Get a category based on the id
    [HttpGet("{id}")]
    public async Task<IActionResult> GetCategory(int id)
    {
        var category = await _context.Categories.FindAsync(id);

        if (category == null)
            return NotFound();

        return Ok(category);
    }

    //Allows an admin to create new categories
    [HttpPost]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Create(Category category)
    {
        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        return Ok(category);
    }


//Updates the name and department for a category.
    [HttpPut("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Update(int id, Category category)
    {
        var existing = await _context.Categories.FindAsync(id);
        if (existing == null) return NotFound();
        existing.Name = category.Name;
        existing.DepartmentId = category.DepartmentId;
        await _context.SaveChangesAsync();
        return NoContent();
    }


//Only admin can delete it, unless its being used by a request in which case it has to be completed/deleted first
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var category = await _context.Categories.FindAsync(id);
        if (category == null) return NotFound();
        if (await _context.MaintenanceRequests.AnyAsync(r => r.CategoryId == id))
            return Conflict("Category is in use.");
        _context.Categories.Remove(category);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}