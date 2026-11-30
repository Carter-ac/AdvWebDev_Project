using System.Text.Json;
using CampusRequests.Models;

namespace CampusRequests.Data;

public static class BuildingSeeder
{
    public static async Task SeedAsync(ApplicationDbContext db, string path)
    {
        if (db.Buildings.Any()) return;

        var json = await File.ReadAllTextAsync(path);
        using var document = JsonDocument.Parse(json);

        foreach (var feature in document.RootElement.GetProperty("features").EnumerateArray())
        {
            var b = feature.GetProperty("attributes");
            if (b.GetProperty("Building_I").ValueKind != JsonValueKind.Number)
                continue;

            db.Buildings.Add(new Building
            {
                ArcGisBuildingId = b.GetProperty("Building_I").GetInt32(),
                Name = b.GetProperty("Building_N").GetString() ?? "Unknown"
            });
        }

        await db.SaveChangesAsync();
    }
}