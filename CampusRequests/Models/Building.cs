using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace CampusRequests.Models;

/// These are just the campus buildings seeded from the public ETSU ARCGIS to be chosen from / interacted with


public class Building
{
    public int Id {get; set;}

    public int ArcGisBuildingId {get; set;}

    [Required, StringLength(120)]
    public required string Name {get; set;}

    [StringLength(10)] //Each name has an abbreviation like A20 for building names
    public string? Abbreviation {get; set;}

    [StringLength(200)] 
    public string? Address {get; set;}

    [StringLength(60)] ///The API shows both main campus and College of Medicine (VA Campus)
    public string? Campus {get; set;}


// This is the link to the API for the buildings, just for storage atm,
// https://services5.arcgis.com/ZYK688A64hFRZ5yX/arcgis/rest/services/Building_Footprints/FeatureServer/0/query?where=1%3D1&outFields=Building_N,Abbreviati,Building_I,Address,Campus&returnGeometry=false&outSR=4326&f=json
}