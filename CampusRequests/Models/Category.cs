using System.ComponentModel.DataAnnotations;
namespace CampusRequests.Models;

public class Category
{
    //This routes each request to a department / its "category" like IT or plumbing etc.
    public int Id {get; set;}


    [Required, StringLength(40)]
    public required string Name {get; set;}
    public int DepartmentId {get; set;}
    public Department? Department {get; set;}
}