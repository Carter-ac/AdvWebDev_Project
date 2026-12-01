using System.ComponentModel.DataAnnotations;

namespace CampusRequests.Models;

public class CreateMaintenanceRequest
{
    [Required, StringLength(1500)]
    public required string Description { get; set; }


    [StringLength(10)]
    public string? Room { get; set; }

    public int BuildingId { get; set; }

    public int CategoryId { get; set; }

    public List<int> TagIds {get; set;} = new();
}