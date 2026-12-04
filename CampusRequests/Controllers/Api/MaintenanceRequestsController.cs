using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CampusRequests.Data;
using CampusRequests.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace CampusRequests.Controllers.Api;

[ApiController]
[Route("api/requests")]

/// <summary>REST API for maintenance requests (student, staff and admin actions).</summary>
public class MaintenanceRequestsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public MaintenanceRequestsController(ApplicationDbContext context)
    {
        _context = context;
    }

    /// <summary>Student submits a new request.</summary>
    [HttpPost]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Create(
        CreateMaintenanceRequest request)
    {
        var category = await _context.Categories
            .FindAsync(request.CategoryId);

        var building = await _context.Buildings
            .FirstOrDefaultAsync(b =>
                b.ArcGisBuildingId == request.BuildingId);

        if (building == null)
        {
            return BadRequest("Building doesn't exist/is null. Sorry");
        }

        if (category == null)
        {
            return BadRequest("Category doesnt exist");
        }

        var tags = await _context.Tags
            .Where(t => request.TagIds.Contains(t.Id))
            .ToListAsync();

        var newRequest = new MaintenanceRequest
        {
            Description = request.Description,
            Room = request.Room,
            BuildingId = building.Id,
            CategoryId = request.CategoryId,
            DepartmentId = category.DepartmentId,
            SubmitterId = User.FindFirstValue(
                ClaimTypes.NameIdentifier)!,
            Tags = tags
        };

        _context.MaintenanceRequests.Add(newRequest);

        await _context.SaveChangesAsync();

        return Ok(new
        {
            newRequest.Id,
            newRequest.Description,
            newRequest.Room,
            newRequest.BuildingId,
            newRequest.CategoryId,
            newRequest.DepartmentId,
            Tags = newRequest.Tags.Select(t => t.Name)
        });
    }

    /// <summary>Returns the signed-in student's requests (used for live status updates).</summary>
    [HttpGet("mine")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Mine()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var items = await _context.MaintenanceRequests
            .Where(r =>
                r.SubmitterId == userId &&
                !r.HiddenBySubmit)
            .Select(r => new
            {
                r.Id,
                Status = r.Status.ToString()
            })
            .ToListAsync();

        return Ok(items);
    }

    /// <summary>Owner or admin edits a request.</summary>
    [HttpPut("{id}")]
    [Authorize]
    public async Task<IActionResult> Update(
        int id, CreateMaintenanceRequest update)
    {
        var request = await _context.MaintenanceRequests
            .Include(r => r.Tags)
            .FirstOrDefaultAsync(r => r.Id == id);

        if (request == null)
            return NotFound();

        if (request.SubmitterId !=
            User.FindFirstValue(ClaimTypes.NameIdentifier) &&
            !User.IsInRole("Admin"))
        {
            return Forbid();
        }

        var category = await _context.Categories
            .FindAsync(update.CategoryId);

        var building = await _context.Buildings
            .FirstOrDefaultAsync(b =>
                b.ArcGisBuildingId == update.BuildingId);

        if (category == null || building == null)
            return BadRequest("Category or building doesn't exist");

        request.Description = update.Description;
        request.Room = update.Room;
        request.BuildingId = building.Id;
        request.CategoryId = category.Id;
        request.DepartmentId = category.DepartmentId;

        request.Tags = await _context.Tags
            .Where(t => update.TagIds.Contains(t.Id))
            .ToListAsync();

        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>Admin deletes a request.</summary>
    [HttpDelete("{id}")]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        var request = await _context.MaintenanceRequests
            .FindAsync(id);

        if (request == null)
            return NotFound();

        _context.MaintenanceRequests.Remove(request);

        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>Staff claims a request in their department (sets In Progress).</summary>
    [HttpPut("{id}/claim")]
    [Authorize(Roles = "Staff")]
    public async Task<IActionResult> Claim(int id)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var staff = await _context.Users.FindAsync(userId);

        var request = await _context.MaintenanceRequests
            .FindAsync(id);

        if (request == null ||
            request.DepartmentId != staff?.DepartmentId ||
            request.Status != RequestStatus.Submitted)
        {
            return NotFound();
        }

        request.Status = RequestStatus.InProgress;

        await _context.SaveChangesAsync();

        return NoContent();
    }

    /// <summary>Staff resolves an in-progress request and records a resolution note.</summary>
    [HttpPut("{id}/resolve")]
    [Authorize(Roles = "Staff")]
    public async Task<IActionResult> Resolve(
        int id, [FromBody] string? text)
    {
        if (User.IsInRole("Admin"))
            return Forbid();

        if (string.IsNullOrWhiteSpace(text) || text.Length > 1500)
        {
            return BadRequest(
                "A resolution note must be between 1 and 1500 characters.");
        }

        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var staff = await _context.Users.FindAsync(userId);

        if (staff == null || staff.DepartmentId == null)
            return Forbid();

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var now = DateTime.UtcNow;

        var changed = await _context.MaintenanceRequests
            .Where(r =>
                r.Id == id &&
                r.DepartmentId == staff.DepartmentId &&
                r.Status == RequestStatus.InProgress)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, RequestStatus.Completed)
                .SetProperty(r => r.DateResolved, (DateTime?)now));

        if (changed == 0)
            return NotFound();

        _context.Notes.Add(new Note
        {
            Text = text.Trim(),
            AuthorId = staff.Id,
            MaintenanceRequestId = id,
            IsResolution = true
        });

        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return NoContent();
    }

    /// <summary>Staff sets a request's priority (1-5).</summary>
    [HttpPut("{id}/priority")]
    [Authorize(Roles = "Staff")]
    public async Task<IActionResult> UpdatePriority(
        int id, [FromBody] int priority)
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        var staff = await _context.Users.FindAsync(userId);

        var request = await _context.MaintenanceRequests
            .FindAsync(id);

        if (request == null)
            return NotFound();

        if (staff?.DepartmentId != request.DepartmentId)
            return Forbid();

        if (priority < 1 || priority > 5)
        {
            return BadRequest(
                "Priority must be between 1 and 5. (1 being lowest, 5 being highest)");
        }

        request.Priority = priority;

        await _context.SaveChangesAsync();

        return NoContent();
    }
}