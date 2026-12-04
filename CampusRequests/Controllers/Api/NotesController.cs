using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using CampusRequests.Data;
using CampusRequests.Models;

namespace CampusRequests.Controllers.Api;

/// <summary>
/// REST API for notes on a maintenance request.
/// Students write normal notes on their own requests; staff write
/// "resolution" notes on completed requests in their department.
/// Only the author may edit or delete a note.
/// </summary>
[ApiController]
[Route("api/notes")]
[Authorize]
public class NotesController : ControllerBase
{
    private readonly ApplicationDbContext _context;

    public NotesController(ApplicationDbContext context) => _context = context;

    /// <summary>Body for PUT</summary>
    public class NoteInput
    {
        [Required, StringLength(1500, MinimumLength = 1)]
        public string Text { get; set; } = "";
    }

    /// <summary>Body for POST</summary>
    public class CreateNoteInput : NoteInput
    {
        public int RequestId { get; set; }
    }

    private string? UserId => User.FindFirstValue(ClaimTypes.NameIdentifier);

    private async Task<ApplicationUser?> CurrentUserAsync()
        => UserId == null ? null : await _context.Users.FindAsync(UserId);

    private static object Shape(Note n) => new
    {
        n.Id,
        n.Text,
        n.DateCreated,
        n.IsResolution,
        n.MaintenanceRequestId
    };

    /// <summary>
    /// Loads a note the caller is allowed to change
    /// Returns the note, or an error result to return immediately
    /// </summary>
    private async Task<(Note? Note, IActionResult? Error)> LoadWritableAsync(int id)
    {
        var user = await CurrentUserAsync();
        if (user == null) return (null, Unauthorized());

        var note = await _context.Notes
            .Include(n => n.MaintenanceRequest)
            .FirstOrDefaultAsync(n => n.Id == id);
        if (note == null) return (null, NotFound());

        // StatusCode 403
        if (note.AuthorId != user.Id) return (null, StatusCode(403));

        var req = note.MaintenanceRequest!;
        bool allowed = note.IsResolution
            ? User.IsInRole("Staff") && user.DepartmentId != null
                && req.DepartmentId == user.DepartmentId
            : User.IsInRole("Student") && req.SubmitterId == user.Id;

        return allowed ? (note, null) : (null, StatusCode(403));
    }

    /// <summary>GET /api/notes?requestId=5 - notes for a request the caller can see.</summary>
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int requestId)
    {
        var user = await CurrentUserAsync();
        if (user == null) return Unauthorized();

        var req = await _context.MaintenanceRequests
            .FirstOrDefaultAsync(r => r.Id == requestId);
        if (req == null) return NotFound();

        bool canRead = User.IsInRole("Admin")
            || (User.IsInRole("Student") && req.SubmitterId == user.Id)
            || (User.IsInRole("Staff") && user.DepartmentId != null
                && req.DepartmentId == user.DepartmentId);
        if (!canRead) return StatusCode(403);

        var notes = await _context.Notes
            .Where(n => n.MaintenanceRequestId == requestId)
            .OrderBy(n => n.DateCreated)
            .ToListAsync();

        return Ok(notes.Select(Shape));
    }

    /// <summary>
    /// POST /api/notes - add a note. Students add a normal note to their own
    /// request; staff add a resolution note to a completed request in their department.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateNoteInput input)
    {
        var user = await CurrentUserAsync();
        if (user == null) return Unauthorized();

        var req = await _context.MaintenanceRequests
            .FirstOrDefaultAsync(r => r.Id == input.RequestId);
        if (req == null) return NotFound();

        bool isResolution;
        if (User.IsInRole("Student"))
        {
            if (req.SubmitterId != user.Id) return StatusCode(403);
            isResolution = false;
        }
        else if (User.IsInRole("Staff"))
        {
            if (user.DepartmentId == null || req.DepartmentId != user.DepartmentId)
                return StatusCode(403);
            if (req.Status != RequestStatus.Completed)
                return BadRequest("Resolution notes can only be added to completed requests.");
            isResolution = true;
        }
        else return StatusCode(403);

        var text = input.Text.Trim();
        if (text.Length == 0) return BadRequest("Note text is required.");

        var note = new Note
        {
            Text = text,
            AuthorId = user.Id,
            MaintenanceRequestId = req.Id,
            IsResolution = isResolution,
            DateCreated = DateTime.UtcNow
        };
        _context.Notes.Add(note);
        await _context.SaveChangesAsync();

        return CreatedAtAction(nameof(List), new { requestId = req.Id }, Shape(note));
    }

    /// <summary>PUT /api/notes/{id} - edit your own note.</summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] NoteInput input)
    {
        var (note, error) = await LoadWritableAsync(id);
        if (error != null) return error;

        var text = input.Text.Trim();
        if (text.Length == 0) return BadRequest("Note text is required.");

        note!.Text = text;
        await _context.SaveChangesAsync();
        return Ok(Shape(note));
    }

    /// <summary>DELETE /api/notes/{id} - delete your own note.</summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        var (note, error) = await LoadWritableAsync(id);
        if (error != null) return error;

        _context.Notes.Remove(note!);
        await _context.SaveChangesAsync();
        return NoContent();
    }
}