using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using CampusRequests.Data;
using CampusRequests.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlite(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = false)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();
builder.Services.AddControllersWithViews();

var app = builder.Build();
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

    // Creates app.db and applies all migrations (tables, departments, categories, tags).
    // This is what lets a fresh clone run without a committed database file.
    await db.Database.MigrateAsync();

    var path = Path.Combine(app.Environment.WebRootPath, "data", "buildings.json");

    await BuildingSeeder.SeedAsync(db, path);

    var roles = scope.ServiceProvider
        .GetRequiredService<RoleManager<IdentityRole>>();

    var users = scope.ServiceProvider
        .GetRequiredService<UserManager<ApplicationUser>>();

    string[] roleNames = { "Student", "Staff", "Admin" };

    foreach (var role in roleNames)
    {
        if (!await roles.RoleExistsAsync(role))
        {
            Ensure(await roles.CreateAsync(
                new IdentityRole(role)));
        }
    }

    // Demo accounts listed in the README. Created only if they don't exist yet.
    // Department 1 = Routine Maintenance (seeded by the migrations).
    await EnsureUserAsync(users, "student@test.com", "Testing123!", "Student");
    await EnsureUserAsync(users, "staff@test.com", "Testing123!", "Staff", departmentId: 1);
    await EnsureUserAsync(users, "admin@test.com", "Testing123!", "Admin");

    var adminEmail = builder.Configuration["Dashboard:AdminEmail"];

    foreach (var user in await users.Users.ToListAsync())
    {
        if (!string.IsNullOrWhiteSpace(adminEmail) &&
        string.Equals(user.Email, adminEmail,
            StringComparison.OrdinalIgnoreCase))
        {
            if (!await users.IsInRoleAsync(user, "Admin"))
            {
                Ensure(await users.AddToRoleAsync(user, "Admin"));
            }
        }

        else if (!(await users.GetRolesAsync(user)).Any())
        {
            Ensure(await users.AddToRoleAsync(user, "Student"));
        }
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();

/// <summary>Throws if an Identity operation failed.</summary>
static void Ensure(IdentityResult result)
{
    if (!result.Succeeded)
    {
        throw new InvalidOperationException(
            string.Join("; ", result.Errors.Select(e => e.Description)));
    }
}

/// <summary>Creates a demo user with a role (and department for staff) if the email is not taken.</summary>
static async Task EnsureUserAsync(
    UserManager<ApplicationUser> users,
    string email,
    string password,
    string role,
    int? departmentId = null)
{
    if (await users.FindByEmailAsync(email) != null)
        return;

    var user = new ApplicationUser
    {
        UserName = email,
        Email = email,
        EmailConfirmed = true,
        DepartmentId = departmentId
    };

    Ensure(await users.CreateAsync(user, password));
    Ensure(await users.AddToRoleAsync(user, role));
}