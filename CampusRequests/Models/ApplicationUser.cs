using Microsoft.AspNetCore.Identity;

namespace CampusRequests.Models;

public class ApplicationUser : IdentityUser
{
    public int? DepartmentId {get; set;}
    public Department? Department {get; set;}
}