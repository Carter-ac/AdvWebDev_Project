using CampusRequests.Data;
using CampusRequests.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace CampusRequests.Controllers;

/// <summary>
/// Role-based dashboards. Students see their own requests, staff see their
/// department's requests, and admins manage users. Notes and resolving are
/// handled by the REST API (api/notes and api/requests/{id}/resolve).
/// </summary>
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

    /// <summary>Sends the signed-in user to the dashboard for their role.</summary>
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

    /// <summary>
    /// Returns the current user if they are a non-admin staff member with a
    /// department; otherwise null.
    /// </summary>
    private async Task<ApplicationUser?> GetDepartmentStaffAsync()
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null ||
            user.DepartmentId == null ||
            !await _userManager.IsInRoleAsync(user, "Staff") ||
            await _userManager.IsInRoleAsync(user, "Admin"))
        {
            return null;
        }

        return user;
    }

    /// <summary>
    /// Staff view of one request in their department, including its notes.
    /// </summary>
    /// <param name="id">Id of the maintenance request.</param>
    [HttpGet]
    public async Task<IActionResult> StaffDetails(int id)
    {
        var staff = await GetDepartmentStaffAsync();

        if (staff == null)
            return Forbid();

        var request = await _context.MaintenanceRequests
            .Include(r => r.Building)
            .Include(r => r.Category)
            .Include(r => r.Notes.OrderBy(n => n.DateCreated))
            .ThenInclude(n => n.Author)
            .FirstOrDefaultAsync(r =>
                r.Id == id &&
                r.DepartmentId == staff.DepartmentId);

        if (request == null)
            return NotFound();

        ViewBag.StaffId = staff.Id;

        return View(request);
    }

    /// <summary>Student dashboard: the student's own visible requests.</summary>
    /// <param name="status">Optional status filter.</param>
    /// <param name="search">Optional text search (description or building).</param>
    [HttpGet]
    public async Task<IActionResult> Student(
        RequestStatus? status, string? search)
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

        IQueryable<MaintenanceRequest> requests =
            _context.MaintenanceRequests
                .Include(r => r.Building)
                .Include(r => r.Category)
                .Include(r => r.Department)
                .Where(r =>
                    r.SubmitterId == user.Id &&
                    !r.HiddenBySubmit);

        if (status.HasValue)
        {
            requests = requests.Where(r =>
                r.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            requests = requests.Where(r =>
                r.Description.Contains(search) ||
                (r.Building != null &&
                 r.Building.Name.Contains(search)));
        }

        return View(await requests
            .OrderByDescending(r => r.DateSubmitted)
            .ToListAsync());
    }

    /// <summary>Staff dashboard: all requests for the staff member's department.</summary>
    /// <param name="status">Optional status filter.</param>
    /// <param name="priority">Optional priority filter.</param>
    /// <param name="search">Optional text search (description, building, submitter email).</param>
    [HttpGet]
    public async Task<IActionResult> Staff(
        RequestStatus? status,
        int? priority,
        string? search)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        if (!await _userManager.IsInRoleAsync(user, "Staff") ||
            await _userManager.IsInRoleAsync(user, "Admin") ||
            user.DepartmentId == null)
        {
            return Forbid();
        }

        var department = await _context.Departments
            .FindAsync(user.DepartmentId);

        ViewBag.DepartmentName = department?.Name;

        IQueryable<MaintenanceRequest> requests =
            _context.MaintenanceRequests
                .Include(r => r.Building)
                .Include(r => r.Category)
                .Include(r => r.Submitter)
                .Include(r => r.Department)
                .Where(r => r.DepartmentId == user.DepartmentId);

        if (status.HasValue)
        {
            requests = requests.Where(r =>
                r.Status == status.Value);
        }

        if (priority.HasValue)
        {
            requests = requests.Where(r =>
                r.Priority == priority.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            requests = requests.Where(r =>
                r.Description.Contains(search) ||
                (r.Building != null &&
                 r.Building.Name.Contains(search)) ||
                (r.Submitter != null &&
                 r.Submitter.Email != null &&
                 r.Submitter.Email.Contains(search)));
        }

        return View(await requests
            .OrderByDescending(r => r.Priority)
            .ThenByDescending(r => r.DateSubmitted)
            .ToListAsync());
    }

    /// <summary>Admin dashboard: list of user accounts with their roles.</summary>
    /// <param name="search">Optional email search.</param>
    [HttpGet]
    public async Task<IActionResult> Admin(string? search)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        if (!await _userManager.IsInRoleAsync(user, "Admin"))
            return Forbid();

        var accounts = _userManager.Users
            .Include(u => u.Department)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            accounts = accounts.Where(u =>
                u.Email != null &&
                u.Email.Contains(search));
        }

        var users = await accounts
            .OrderBy(u => u.Email)
            .ToListAsync();

        var dashboardUsers = new List<DashboardUser>();

        foreach (var account in users)
        {
            dashboardUsers.Add(new DashboardUser(
                account,
                await _userManager.GetRolesAsync(account)));
        }

        return View(dashboardUsers);
    }

    /// <summary>Admin view of one user: roles, departments and their requests.</summary>
    /// <param name="id">Id of the user account.</param>
    [HttpGet]
    public async Task<IActionResult> UserProfile(string id)
    {
        var user = await _userManager.GetUserAsync(User);

        if (user == null)
            return Challenge();

        if (!await _userManager.IsInRoleAsync(user, "Admin"))
            return Forbid();

        var account = await _userManager.Users
            .Include(u => u.Department)
            .FirstOrDefaultAsync(u => u.Id == id);

        if (account == null)
            return NotFound();

        ViewBag.Roles = await _userManager.GetRolesAsync(account);

        ViewBag.Departments = await _context.Departments
            .OrderBy(d => d.Name)
            .ToListAsync();

        ViewBag.Requests = await _context.MaintenanceRequests
            .Include(r => r.Building)
            .Include(r => r.Category)
            .Include(r => r.Department)
            .Where(r => r.SubmitterId == account.Id)
            .OrderByDescending(r => r.DateSubmitted)
            .ToListAsync();

        return View(account);
    }
}

/// <summary>A user account paired with its role names, for the admin dashboard.</summary>
public record DashboardUser(
    ApplicationUser User,
    IList<string> Roles);