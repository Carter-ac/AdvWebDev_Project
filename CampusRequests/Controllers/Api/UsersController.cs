using CampusRequests.Data;
using CampusRequests.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusRequests.Controllers.Api;

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Admin")]

/// <summary>REST API for user accounts. Admin only.</summary>
public class UsersController(UserManager<ApplicationUser> users, ApplicationDbContext db) : ControllerBase
{
    public class RoleInput
    {
        public string Role { get; set; } = "";
        public int? DepartmentId { get; set; }
    }

    /// <summary>Changes a user's role (and department for staff).</summary>
    [HttpPut("{id}/role")]
    public async Task<IActionResult> SetRole(string id, RoleInput input)
    {
        var user = await users.FindByIdAsync(id);

        if (user == null)
            return NotFound();

        if (await users.IsInRoleAsync(user, "Admin"))
            return BadRequest("Cannot change an admin's role.");

        if (input.Role != "Student" && input.Role != "Staff")
            return BadRequest("Invalid role.");

        if (input.Role == "Staff" && input.DepartmentId == null)
            return BadRequest("Staff needs a department.");

        var currentRoles = await users.GetRolesAsync(user);

        await users.RemoveFromRolesAsync(user, currentRoles);

        await users.AddToRoleAsync(user, input.Role);

        user.DepartmentId = input.Role == "Staff"
            ? input.DepartmentId
            : null;

        await users.UpdateAsync(user);

        return NoContent();
    }
}