using Microsoft.AspNetCore.Identity;

namespace CampusRequests.Models;

//Forgot to add this, identityuser automatically deals with creating accounts and etc. Just stole it from another project I made for serverside i believe.
public class ApplicationUser : IdentityUser
{
    public int? DepartmentId {get; set;}
    public Department? Department {get; set;}
}