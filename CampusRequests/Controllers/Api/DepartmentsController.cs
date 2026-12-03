using System.ComponentModel.DataAnnotations;
using CampusRequests.Data;
using CampusRequests.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusRequests.Controllers.Api;

/// REST API for departments. Admin only.
[ApiController]
[Route("api/departments")]
[Authorize(Roles = "Admin")]
public class DepartmentsController(ApplicationDbContext db) : ControllerBase
{
    public class DepartmentInput
    {
        [Required, StringLength(50)]
        public string Name { get; set; } = "";
    }

    /// Lists every department with how many categories and staff it has.
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var departments = await db.Departments
            .OrderBy(d => d.Name)
            .Select(d => new { d.Id, d.Name, Categories = d.Categories.Count, Staff = d.Staff.Count })
            .ToListAsync();
        return Ok(departments);
    }

    /// Gets one department.
    [HttpGet("{id}")]
    public async Task<IActionResult> GetOne(int id)
    {
        var department = await db.Departments.FindAsync(id);
        return department == null ? NotFound() : Ok(new { department.Id, department.Name });
    }

    /// Creates a department. Names must be unique.
    [HttpPost]
    public async Task<IActionResult> Create(DepartmentInput input)
    {
        var name = input.Name.Trim();
        if (await db.Departments.AnyAsync(d => d.Name.ToLower() == name.ToLower()))
            return Conflict("A department with that name already exists.");

        var department = new Department { Name = name };
        db.Departments.Add(department);
        await db.SaveChangesAsync();
        return Ok(new { department.Id, department.Name });
    }

    /// Renames a department.
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, DepartmentInput input)
    {
        var department = await db.Departments.FindAsync(id);
        if (department == null) return NotFound();

        var name = input.Name.Trim();
        if (await db.Departments.AnyAsync(d => d.Id != id && d.Name.ToLower() == name.ToLower()))
            return Conflict("A department with that name already exists.");

        department.Name = name;
        await db.SaveChangesAsync();
        return NoContent();
    }

    /// Deletes a department, unless categories, staff, or requests still use it.
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var department = await db.Departments.FindAsync(id);
        if (department == null) return NotFound();

        if (await db.Categories.AnyAsync(c => c.DepartmentId == id))
            return Conflict("This department still has categories. Move or delete them first.");
        if (await db.Users.AnyAsync(u => u.DepartmentId == id))
            return Conflict("Staff are still assigned to this department.");
        if (await db.MaintenanceRequests.AnyAsync(r => r.DepartmentId == id))
            return Conflict("Requests still belong to this department.");

        db.Departments.Remove(department);
        await db.SaveChangesAsync();
        return NoContent();
    }
}