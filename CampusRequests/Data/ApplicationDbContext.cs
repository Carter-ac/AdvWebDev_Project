using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

using CampusRequests.Models;

namespace CampusRequests.Data;
public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Building> Buildings => Set<Building>();
    public DbSet<Department> Departments => Set<Department>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<MaintenanceRequest> MaintenanceRequests => Set<MaintenanceRequest>();
    public DbSet<Note> Notes => Set<Note>();
    public DbSet<Tag> Tags => Set<Tag>();
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        
        // Building
        builder.Entity<Building>(e =>
        {
            e.HasIndex(b => b.ArcGisBuildingId).IsUnique();
        });
        
        // Departments
        builder.Entity<Department>(e =>
        {
            e.HasIndex(d => d.Name).IsUnique();
            e.HasMany(d => d.Staff)
             .WithOne(u => u.Department)
             .HasForeignKey(u => u.DepartmentId)
             .OnDelete(DeleteBehavior.SetNull);
        });
        
        // Categories
        builder.Entity<Category>(e =>
        {
            e.HasIndex(c => new { c.DepartmentId, c.Name }).IsUnique();
            e.HasOne(c => c.Department)
             .WithMany(d => d.Categories)
             .HasForeignKey(c => c.DepartmentId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        //Departments seed
        builder.Entity<Department>().HasData(
            new Department { Id = 1, Name = "Routine Maintenance"},
            new Department { Id = 2, Name = "IT"},
            new Department { Id = 3, Name = "Grounds / Landscaping"}
        );

        builder.Entity<Category>().HasData(
            new Category { Id = 1, Name = "Plumbing", DepartmentId = 1},
            new Category { Id = 2, Name = "Electrical", DepartmentId = 1},
            new Category { Id = 3, Name = "Heating/Cooling", DepartmentId = 1},
            new Category { Id = 4, Name = "General maintenance", DepartmentId = 1},
            new Category { Id = 5, Name = "Campus Computer Issue", DepartmentId = 2},
            new Category { Id = 6, Name = "Website Issues", DepartmentId = 2},
            new Category { Id = 7, Name = "Classroom Technology", DepartmentId = 2},
            new Category { Id = 8, Name = "Audio/Visual Equipment", DepartmentId = 2},
            new Category { Id = 9, Name = "Landscaping", DepartmentId = 3 },
            new Category { Id = 10, Name = "Outdoor Lighting", DepartmentId = 3 },
            new Category { Id =11, Name = "Sidewalk Repairs", DepartmentId = 3 }
        );

        //Maintenanc e
        builder.Entity<MaintenanceRequest>(e =>
        {
            e.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
            e.HasIndex(r => r.Status);
            e.HasIndex(r => r.DepartmentId);
            e.HasIndex(r => r.SubmitterId);
            
            e.HasOne(r => r.Submitter)
             .WithMany()
             .HasForeignKey(r => r.SubmitterId)
             .OnDelete(DeleteBehavior.Restrict);
 
            e.HasOne(r => r.Building)
             .WithMany()
             .HasForeignKey(r => r.BuildingId)
             .OnDelete(DeleteBehavior.Restrict);
 
            e.HasOne(r => r.Category)
             .WithMany()
             .HasForeignKey(r => r.CategoryId)
             .OnDelete(DeleteBehavior.Restrict);
 
            e.HasOne(r => r.Department)
             .WithMany()
             .HasForeignKey(r => r.DepartmentId)
             .OnDelete(DeleteBehavior.Restrict);
 
            e.HasMany(r => r.Notes)
            .WithOne(n => n.MaintenanceRequest)
            .HasForeignKey(n => n.MaintenanceRequestId)
            .OnDelete(DeleteBehavior.Cascade);
 
            e.HasMany(r => r.Tags)
             .WithMany(t => t.Requests);
        });
 
        // notes
        builder.Entity<Note>(e =>
        {
            e.HasOne(n => n.Author)
             .WithMany()
             .HasForeignKey(n => n.AuthorId)
             .OnDelete(DeleteBehavior.Restrict);
        });
        
        // tags
        builder.Entity<Tag>(e =>
        {
            e.HasIndex(t => t.Name).IsUnique();
        });

        //Tag seeding
        builder.Entity<Tag>().HasData(
            new Tag { Id = 1, Name = "Recurring Issue"},
            new Tag { Id = 2, Name = "Safety Concern"},
            new Tag { Id = 3, Name = "Accessibility issue"},
            new Tag { Id = 4, Name = "Damaged Equipment"},
            new Tag { Id = 5, Name = "Multiple locations"},
            new Tag { Id = 6, Name = "Health Concern"},
            new Tag { Id = 7, Name = "Unusual Damage"} //Just gonna lump things like property and water damage together.
        );
    }
}

