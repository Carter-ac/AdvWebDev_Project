using Microsoft.AspNetCore.Mvc;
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
    public async Task<IActionResult> Create(CreateMaintenanceRequest request)
    {

        if (User.Identity?.IsAuthenticated != true)
        {
            return Unauthorized();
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

        var newRequest = new MaintenanceRequest
        {
            Description = request.Description,
            Room = request.Room,
            BuildingId = building.Id,
            CategoryId = request.CategoryId,
            DepartmentId = category.DepartmentId,
            SubmitterId = User.FindFirstValue(ClaimTypes.NameIdentifier)!
        };

        _context.MaintenanceRequests.Add(newRequest);
        await _context.SaveChangesAsync();

        return Ok(newRequest);
    }
}