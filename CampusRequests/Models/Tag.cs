using System.ComponentModel.DataAnnotations;

namespace CampusRequests.Models;

//Just  a label we can attach to requests like "Recurring issue"

public class Tag
{
    public int Id {get; set;}

    [Required, StringLength(30)]
    public required string Name {get; set;}

    public List<MaintenanceRequest> Requests {get; set;} = new();
}