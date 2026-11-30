using System.ComponentModel.DataAnnotations;
namespace CampusRequests.Models;

public class Department
{
    public int Id {get; set;}
    [Required, StringLength(50)]
    public required string Name {get; set;}
    public List<Category> Categories {get; set;} = new();
    public List<ApplicationUser> Staff {get; set;} = new();
}