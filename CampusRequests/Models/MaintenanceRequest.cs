using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace CampusRequests.Models;

//Just the status states for the request
public enum RequestStatus {Submitted, InProgress, Completed}

public class MaintenanceRequest
{
    public int Id {get; set;}
    [Required, StringLength(1500)]
    public required string Description {get; set;}

    public RequestStatus Status {get; set;} = RequestStatus.Submitted;
    [Range(1,5)] //1 is the lowest and 5 is the highest. can be set by maintenance staff to give things priority. Not by client
    public int Priority { get; set; } = 1;//forgot this 
    
    public DateTime DateSubmitted {get; set;} = DateTime.Now;
    public DateTime? DateResolved {get; set;}

//Lets a user hide a completed request
    public bool HiddenBySubmit {get; set;}

    [StringLength(10)]
    public string? Room {get; set;}

    public required string SubmitterId {get; set;}
    public ApplicationUser? Submitter {get; set;}

    public int BuildingId { get; set; }
    public Building? Building { get; set; }
    
    public int CategoryId { get; set; }
    public Category? Category { get; set; }

//Taken from category's department when the request is created.
    public int DepartmentId { get; set; }
    public Department? Department { get; set; }

    public List<Note> Notes { get; set; } = new();
    public List<Tag> Tags { get; set; } = new();
}