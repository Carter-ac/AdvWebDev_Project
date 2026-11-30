using System.ComponentModel.DataAnnotations;

namespace CampusRequests.Models;

/// A note for the request that can be added by the one who submitted it or by the one who resolved.
public class Note
{
    public int Id { get; set; }

    [Required, StringLength(1500)]
    public required string Text { get; set; }

    public DateTime DateCreated { get; set; } = DateTime.UtcNow;

    /// Just a bool thatll turn true when the staff writes a note about what got fixed / confirms
    public bool IsResolution { get; set; }

    public int MaintenanceRequestId { get; set; }
    public MaintenanceRequest? MaintenanceRequest { get; set; }


    public required string AuthorId { get; set; }
    public ApplicationUser? Author { get; set; }
}