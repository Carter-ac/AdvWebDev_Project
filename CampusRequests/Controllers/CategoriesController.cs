using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using CampusRequests.Data;
using CampusRequests.Models;

namespace CampusRequests.Controllers;

[Authorize(Roles = "Admin")]
public class CategoriesController : Controller
{
    private readonly ApplicationDbContext _context;

    public CategoriesController(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        //this is to make a dropdown
        ViewBag.Departments = await _context.Departments.ToListAsync();

        var categories = await _context.Categories.Include(c => c.Department).ToListAsync();
        return View(categories);
    }
    //Simple create
    [HttpPost]
    public async Task<IActionResult> Create(Category category)
    {
        if (!ModelState.IsValid)
            return RedirectToAction("Index");

        _context.Categories.Add(category);
        await _context.SaveChangesAsync();

        return RedirectToAction("Index");
    }



    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var category = await _context.Categories.FindAsync(id);

        if (category == null) return NotFound();

        ViewBag.Departments = await _context.Departments.ToListAsync();

        return View(category);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(Category category)
    {
        var existing = await _context.Categories.FindAsync(category.Id);

        if (existing == null) return NotFound();

        existing.Name = category.Name;
        existing.DepartmentId = category.DepartmentId;

        await _context.SaveChangesAsync();

        return RedirectToAction("Index");
    }

    [HttpPost]
public async Task<IActionResult> Delete(int id)
{
    var category = await _context.Categories.FindAsync(id);

    if (category == null)
        return NotFound();

     if (await _context.MaintenanceRequests.AnyAsync(r => r.CategoryId == id))
    {
        TempData["Message"] = "This category cannot be deleted because it is being used by a request.";
        return RedirectToAction("Index");
    }

     _context.Categories.Remove(category);
    await _context.SaveChangesAsync();

    TempData["Message"] = "Category successfully deleted.";

    return RedirectToAction("Index");
}


}