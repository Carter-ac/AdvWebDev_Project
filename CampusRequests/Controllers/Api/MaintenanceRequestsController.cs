using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CampusRequests.Data;
using CampusRequests.Models;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
//This will get the ID from a logged in user for authentication (That way not just anyone can request maintenance (submitterID))

namespace CampusRequests.Controllers.Api;

[ApiController]
[Route("api/requests")]
public class MaintenanceRequestsController : ControllerBase
{
    private readonly ApplicationDbContext _context;

      public MaintenanceRequestsController(ApplicationDbContext context)
    {
        _context = context;
    }


    
    [HttpPost]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Create(CreateMaintenanceRequest request)
    {

        if (User.Identity?.IsAuthenticated != true)
        {
            return Unauthorized();
        }

        if (User.IsInRole("Staff") || User.IsInRole("Admin"))
        {
            return Forbid();
        }
        
        var category = await _context.Categories.FindAsync(request.CategoryId);
        var building = await _context.Buildings.FirstOrDefaultAsync(b => b.ArcGisBuildingId == request.BuildingId);

        if (building == null)
        {
            return BadRequest("Building doesn't exist/is null. Sorry");
        }

        if (category == null)
        {
            return BadRequest("Category doesnt exist");
        }

        var tags = await _context.Tags.Where(t => request.TagIds.Contains(t.Id)).ToListAsync();

        var newRequest = new MaintenanceRequest
        {
            Description = request.Description,
            Room = request.Room,
            BuildingId = building.Id,
            CategoryId = request.CategoryId,
            DepartmentId = category.DepartmentId,
            SubmitterId = User.FindFirstValue(ClaimTypes.NameIdentifier)!,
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
        //So originally, maintenance request had a collection of tags but tags had a collection of requests creating a loop. I could not figure it out for the life of me so Chat helped me out by telling me to return only the info needed instead of the entire object.
    }
    
    /// Returns the id and status of the current student's visible requests,
    /// so the page can refresh status badges without a reload.
    [HttpGet("mine")]
    [Authorize(Roles = "Student")]
    public async Task<IActionResult> Mine()
    {
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;

        var items = await _context.MaintenanceRequests
            .Where(r => r.SubmitterId == userId && !r.HiddenBySubmit)
            .Select(r => new { r.Id, Status = r.Status.ToString() })
            .ToListAsync();

        return Ok(items);
    }
}