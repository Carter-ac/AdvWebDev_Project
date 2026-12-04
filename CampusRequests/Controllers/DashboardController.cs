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

    [HttpPost]
    public async Task<IActionResult> ResolveWithNote(
        int id, string? text)
    {
        var staff = await GetDepartmentStaffAsync();

        if (staff == null)
            return Forbid();

        if (string.IsNullOrWhiteSpace(text) || text.Length > 1500)
        {
            TempData["Error"] =
                "A resolution note must be between 1 and 1500 characters.";

            return RedirectToAction(nameof(StaffDetails), new { id });
        }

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

        return RedirectToAction(nameof(StaffDetails), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> EditResolutionNote(
        int id, int noteId, string? text)
    {
        var staff = await GetDepartmentStaffAsync();

        if (staff == null)
            return Forbid();

        var note = await _context.Notes.FirstOrDefaultAsync(n =>
            n.Id == noteId &&
            n.MaintenanceRequestId == id &&
            n.AuthorId == staff.Id &&
            n.IsResolution &&
            n.MaintenanceRequest!.DepartmentId == staff.DepartmentId);

        if (note == null)
            return NotFound();

        if (string.IsNullOrWhiteSpace(text) || text.Length > 1500)
        {
            TempData["Error"] =
                "A resolution note must be between 1 and 1500 characters.";

            return RedirectToAction(nameof(StaffDetails), new { id });
        }

        note.Text = text.Trim();

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(StaffDetails), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> DeleteResolutionNote(
        int id, int noteId)
    {
        var staff = await GetDepartmentStaffAsync();

        if (staff == null)
            return Forbid();

        var note = await _context.Notes.FirstOrDefaultAsync(n =>
            n.Id == noteId &&
            n.MaintenanceRequestId == id &&
            n.AuthorId == staff.Id &&
            n.IsResolution &&
            n.MaintenanceRequest!.DepartmentId == staff.DepartmentId);

        if (note == null)
            return NotFound();

        _context.Notes.Remove(note);

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(StaffDetails), new { id });
    }

    [HttpPost]
    public async Task<IActionResult> AddResolutionNote(
        int id, string? text)
    {
        var staff = await GetDepartmentStaffAsync();

        if (staff == null)
            return Forbid();

        var requestExists = await _context.MaintenanceRequests
            .AnyAsync(r =>
                r.Id == id &&
                r.DepartmentId == staff.DepartmentId &&
                r.Status == RequestStatus.Completed);

        if (!requestExists)
            return NotFound();

        if (string.IsNullOrWhiteSpace(text) || text.Length > 1500)
        {
            TempData["Error"] =
                "A resolution note must be between 1 and 1500 characters.";

            return RedirectToAction(nameof(StaffDetails), new { id });
        }

        _context.Notes.Add(new Note
        {
            Text = text.Trim(),
            AuthorId = staff.Id,
            MaintenanceRequestId = id,
            IsResolution = true
        });

        await _context.SaveChangesAsync();

        return RedirectToAction(nameof(StaffDetails), new { id });
    }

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

public record DashboardUser(
    ApplicationUser User,
    IList<string> Roles);