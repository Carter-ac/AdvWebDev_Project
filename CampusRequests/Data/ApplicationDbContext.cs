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
        
        // ---------- Building ----------
        builder.Entity<Building>(e =>
        {
            e.HasIndex(b => b.ArcGisBuildingId).IsUnique();
        });
        
        // ---------- Department ----------
        builder.Entity<Department>(e =>
        {
            e.HasIndex(d => d.Name).IsUnique();
            e.HasMany(d => d.Staff)
             .WithOne(u => u.Department)
             .HasForeignKey(u => u.DepartmentId)
             .OnDelete(DeleteBehavior.SetNull);
        });
        
        // ---------- Category ----------
        builder.Entity<Category>(e =>
        {
            e.HasIndex(c => new { c.DepartmentId, c.Name }).IsUnique();
            e.HasOne(c => c.Department)
             .WithMany(d => d.Categories)
             .HasForeignKey(c => c.DepartmentId)
             .OnDelete(DeleteBehavior.Cascade);
        });

        // ---------- MaintenanceRequest ----------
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
             .WithOne()
             .HasForeignKey(n => n.MaintenanceRequestId)
             .OnDelete(DeleteBehavior.Cascade);
 
            e.HasMany(r => r.Tags)
             .WithMany(t => t.Requests);
        });
 
        // ---------- Note ----------
        builder.Entity<Note>(e =>
        {
            e.HasOne(n => n.Author)
             .WithMany()
             .HasForeignKey(n => n.AuthorId)
             .OnDelete(DeleteBehavior.Restrict);
        });
        
        // ---------- Tag ----------
        builder.Entity<Tag>(e =>
        {
            e.HasIndex(t => t.Name).IsUnique();
        });
    }
}

