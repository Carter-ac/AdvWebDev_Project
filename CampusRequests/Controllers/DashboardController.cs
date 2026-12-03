using CampusRequests.Data;
using CampusRequests.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusRequests.Controllers;

[Authorize]
[AutoValidateAntiforgeryToken]
public class DashboardController : Controller
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    public DashboardController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager)
    {
        _context = context;
        _userManager = userManager;
    }

    public async Task<IActionResult> Index()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();
        
        if (await _userManager.IsInRoleAsync(user, "Admin"))
        {
            return RedirectToAction(nameof(Admin));
        }

        if (await _userManager.IsInRoleAsync(user, "Staff"))
        {
            return RedirectToAction(nameof(Staff));
        }

        return RedirectToAction(nameof(Student));
    }

    [HttpGet]
    public async Task<IActionResult> Student(RequestStatus? status, string? search)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        if (await _userManager.IsInRoleAsync(user, "Admin") ||
            await _userManager.IsInRoleAsync(user, "Staff") ||
            !await _userManager.IsInRoleAsync(user, "Student"))
        {
            return Forbid();
        }

        IQueryable<MaintenanceRequest> requests = _context.MaintenanceRequests
            .Include(r => r.Building)
            .Include(r => r.Category)
            .Include(r => r.Department)
            .Where(r => r.SubmitterId == user.Id && !r.HiddenBySubmit);

        if (status.HasValue)
            requests = requests.Where(r => r.Status == status.Value);

        if (!string.IsNullOrWhiteSpace(search))
        {
            requests = requests.Where(r =>
                r.Description.Contains(search) ||
                (r.Building != null && r.Building.Name.Contains(search)));
        }

        return View(await requests
            .OrderByDescending(r => r.DateSubmitted)
            .ToListAsync());
    }

    [HttpGet]
    public async Task<IActionResult> Staff(
        RequestStatus? status,
        int? departmentId,
        string? search)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        bool isAdmin = await _userManager.IsInRoleAsync(user, "Admin");

        bool isStaff = !isAdmin &&
            await _userManager.IsInRoleAsync(user, "Staff");

        ViewBag.Mode = isAdmin ? "Admin" :
                       isStaff ? "Staff" : "Student";

        IQueryable<MaintenanceRequest> requests =
            _context.MaintenanceRequests
                .Include(r => r.Building)
                .Include(r => r.Category)
                .Include(r => r.Department)
                .Include(r => r.Submitter);

        if (isStaff)
        {
            if (user.DepartmentId == null)
                return Forbid();

            requests = requests.Where(r =>
                r.DepartmentId == user.DepartmentId);
        }

        else if (!isAdmin)
        {
            requests = requests.Where(r =>
                r.SubmitterId == user.Id);
        }

        if (isAdmin && departmentId.HasValue)
        {
            requests = requests.Where(r =>
                r.DepartmentId == departmentId);
        }

        if (status.HasValue)
        {
            requests = requests.Where(r =>
                r.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            requests = requests.Where(r =>
                r.Description.Contains(search) ||
                (r.Building != null &&
                 r.Building.Name.Contains(search)));
        }

        ViewBag.Departments = await _context.Departments
            .OrderBy(d => d.Name)
            .ToListAsync();

        return View(await requests
            .OrderByDescending(r => r.Priority)
            .ThenByDescending(r => r.DateSubmitted)
            .ToListAsync());
    }

    [HttpPost]
    public async Task<IActionResult> Claim(int id)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null ||
            !await _userManager.IsInRoleAsync(user, "Staff") ||
            user.DepartmentId == null)
        {
            return Forbid();
        }

        var changed = await _context.MaintenanceRequests
            .Where(r => r.Id == id &&
                        r.DepartmentId == user.DepartmentId &&
                        r.Status == RequestStatus.Submitted)
            .ExecuteUpdateAsync(s => s.SetProperty(
                r => r.Status, RequestStatus.InProgress));

        TempData["Message"] = changed == 1
            ? "Request is now in progress."
            : "Request unavailable or already started.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Resolve(int id)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        bool isAdmin = await _userManager.IsInRoleAsync(user, "Admin");
        bool isStaff = await _userManager.IsInRoleAsync(user, "Staff");

        if (!isAdmin && (!isStaff || user.DepartmentId == null))
            return Forbid();

        var changed = await _context.MaintenanceRequests
            .Where(r => r.Id == id &&
                (isAdmin || r.DepartmentId == user.DepartmentId) &&
                r.Status == RequestStatus.InProgress)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, RequestStatus.Completed)
                .SetProperty(r => r.DateResolved, (DateTime?)DateTime.UtcNow));

        TempData["Message"] = changed == 1
            ? "Request completed."
            : "Request unavailable or not in progress.";

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null ||
            !await _userManager.IsInRoleAsync(user, "Admin"))
            return Forbid();

        var request = await _context.MaintenanceRequests
            .FindAsync(id);

        if (request == null)
            return NotFound();

        _context.MaintenanceRequests.Remove(request);

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(Index));
    }

    public async Task<IActionResult> ManageUsers()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null ||
            !await _userManager.IsInRoleAsync(user, "Admin"))
            return Forbid();

        var users = await _userManager.Users
            .OrderBy(u => u.Email)
            .ToListAsync();

        var dashboardUsers = new List<DashboardUser>();

        foreach (var account in users)
        {
            dashboardUsers.Add(new DashboardUser(
                account,
                await _userManager.GetRolesAsync(account)));
        }

        ViewBag.Departments = await _context.Departments
            .OrderBy(d => d.Name)
            .ToListAsync();

        return View(dashboardUsers);
    }

    [HttpPost]
    public async Task<IActionResult> SetRole(
        string id,
        string role,
        int? departmentId)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null ||
            !await _userManager.IsInRoleAsync(user, "Admin"))
            return Forbid();

        var target = await _userManager.FindByIdAsync(id);

        if (target == null)
            return NotFound();

        if (await _userManager.IsInRoleAsync(target, "Admin"))
            return BadRequest();

        if (role != "Student" && role != "Staff")
            return BadRequest();

        if (role == "Staff" &&
            !await _context.Departments.AnyAsync(
                d => d.Id == departmentId))
        {
            return BadRequest("Staff must have a department.");
        }

        await using var transaction =
            await _context.Database.BeginTransactionAsync();

        var currentRoles =
            await _userManager.GetRolesAsync(target);

        var result = await _userManager.RemoveFromRolesAsync(
            target, currentRoles.Where(r => r != role));

        if (result.Succeeded && !currentRoles.Contains(role))
        {
            result = await _userManager.AddToRoleAsync(target, role);
        }

        if (result.Succeeded)
        {
            target.DepartmentId =
                role == "Staff" ? departmentId : null;

            result = await _userManager.UpdateAsync(target);
        }

        if (result.Succeeded)
        {
            result = await _userManager.UpdateSecurityStampAsync(target);
        }

        if (!result.Succeeded)
        {
            return BadRequest(string.Join("; ",
                result.Errors.Select(e => e.Description)));
        }

        await transaction.CommitAsync();

        return RedirectToAction(nameof(ManageUsers));
    }
}

public record DashboardUser(
    ApplicationUser User,
    IList<string> Roles);
