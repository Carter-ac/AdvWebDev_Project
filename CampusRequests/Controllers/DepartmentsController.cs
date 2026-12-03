using CampusRequests.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusRequests.Controllers;

/// Admin page for managing departments. The page itself calls /api/departments.
[Authorize(Roles = "Admin")]
public class DepartmentsController(ApplicationDbContext db) : Controller
{
    public async Task<IActionResult> Index()
    {
        var departments = await db.Departments
            .Include(d => d.Categories)
            .Include(d => d.Staff)
            .OrderBy(d => d.Name)
            .ToListAsync();
        return View(departments);
    }
}