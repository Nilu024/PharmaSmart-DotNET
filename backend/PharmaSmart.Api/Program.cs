using System.Text;
using System.Security.Claims;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PharmaSmart.Api.Data;
using PharmaSmart.Api.Models;
using PharmaSmart.Api.Services;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;
var connectionString = config.GetConnectionString("Default");
if (string.IsNullOrWhiteSpace(connectionString) || connectionString.Contains("CHANGE_ME", StringComparison.Ordinal))
    throw new InvalidOperationException(
        "Set ConnectionStrings__Default to a valid MySQL connection string (for example, in Git Bash: export ConnectionStrings__Default='Server=localhost;Port=3306;Database=pharmasmart;User=<user>;Password=<password>;').");

var key = config["Jwt:Key"];
if (string.IsNullOrEmpty(key) || Encoding.UTF8.GetByteCount(key) < 32)
    throw new InvalidOperationException("Set Jwt:Key to at least 32 characters (env var Jwt__Key).");

builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(options => options.UseMySQL(connectionString));
builder.Services.AddScoped<TokenService>();
builder.Services.AddHostedService<ExpiryMonitorService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = config["Jwt:Issuer"],
            ValidAudience = config["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
            ValidateIssuerSigningKey = true,
            ClockSkew = TimeSpan.FromMinutes(1)
        };
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var idText = context.Principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!long.TryParse(idText, out var userId))
                {
                    context.Fail("The token does not contain a valid user id.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var currentUser = await db.Users.AsNoTracking()
                    .SingleOrDefaultAsync(user => user.Id == userId, context.HttpContext.RequestAborted);
                if (currentUser is null || currentUser.Status != "Active")
                {
                    context.Fail("The account is inactive or no longer exists.");
                    return;
                }

                if (context.Principal?.Identity is ClaimsIdentity identity)
                {
                    foreach (var claim in identity.FindAll(ClaimTypes.Role).ToList())
                        identity.RemoveClaim(claim);
                    identity.AddClaim(new Claim(ClaimTypes.Role, currentUser.Role));
                }
            }
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

Console.WriteLine("==================================");
Console.WriteLine($"Environment: {app.Environment.EnvironmentName}");
Console.WriteLine($"Is Development: {app.Environment.IsDevelopment()}");
Console.WriteLine("==================================");

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    db.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS `unit_catalog` (
            `id` bigint NOT NULL AUTO_INCREMENT,
            `name` varchar(255) NOT NULL,
            `abbreviation` varchar(255) NULL,
            `description` varchar(255) NULL,
            `is_active` tinyint(1) NOT NULL,
            PRIMARY KEY (`id`),
            UNIQUE KEY `IX_unit_catalog_name` (`name`)
        ) ENGINE=InnoDB;
        """);

    foreach (var (name, description) in new[]
    {
        ("Admin", "Pharmacy owner and application administrator"),
        ("Pharmacist", "Dispensing and prescription verification"),
        ("Cashier", "Sales and payment processing"),
        ("Inventory Manager", "Purchasing and stock control")
    })
    {
        if (!db.Roles.Any(role => role.RoleName == name))
            db.Roles.Add(new Role { RoleName = name, Description = description });
    }

    if (!db.MedicineCategories.Any(category => category.Name == "Uncategorized"))
        db.MedicineCategories.Add(new MedicineCategory { Name = "Uncategorized" });
    if (!db.Manufacturers.Any(manufacturer => manufacturer.Name == "Unspecified"))
        db.Manufacturers.Add(new Manufacturer { Name = "Unspecified", ContactPerson = "N/A", Phone = "0000000", Email = "noreply@example.invalid", Address = "Not specified" });
    foreach (var (name, abbreviation) in new[] { ("Unit", "u"), ("Tablet", "tab"), ("Capsule", "cap"), ("Strip", "strip"), ("Box", "box"), ("Bottle", "btl"), ("Millilitre", "ml"), ("Gram", "g"), ("Vial", "vial"), ("Pack", "pack") })
    {
        if (!db.MedicineUnits.Any(unit => unit.Name == name))
            db.MedicineUnits.Add(new MedicineUnit { Name = name, Abbreviation = abbreviation });
    }

    db.SaveChanges();

    var bootstrapEmail = app.Environment.IsDevelopment()
        ? "admin@pharmasmart.local"
        : config["Bootstrap:AdminEmail"];
    var bootstrapPassword = app.Environment.IsDevelopment()
        ? "Admin@1234567"
        : config["Bootstrap:AdminPassword"];
    if (!db.Users.Any(user => user.Role == "Admin" && user.Status == "Active"))
    {
        if (string.IsNullOrWhiteSpace(bootstrapEmail) || string.IsNullOrWhiteSpace(bootstrapPassword)
            || bootstrapPassword.Length < 12)
            throw new InvalidOperationException(
                $"No active administrator exists in the {app.Environment.EnvironmentName} environment. " +
                "For local development set ASPNETCORE_ENVIRONMENT=Development; otherwise configure " +
                "Bootstrap__AdminEmail and Bootstrap__AdminPassword (at least 12 characters).");

        var admin = db.Users.SingleOrDefault(user => user.Email == bootstrapEmail.Trim().ToLowerInvariant())
            ?? new User { FullName = "Admin", Email = bootstrapEmail.Trim().ToLowerInvariant() };
        admin.Role = "Admin";
        admin.Status = "Active";
        admin.PasswordHash = new PasswordHasher<User>().HashPassword(admin, bootstrapPassword);
        admin.UpdatedAt = DateTime.UtcNow;
        if (admin.Id == 0)
        {
            admin.CreatedAt = DateTime.UtcNow;
            db.Users.Add(admin);
        }
        db.SaveChanges();
        var adminRole = db.Roles.Single(role => role.RoleName == "Admin");
        if (!db.UserRoles.Any(item => item.UserId == admin.Id && item.RoleId == adminRole.Id))
            db.UserRoles.Add(new UserRole { UserId = admin.Id, RoleId = adminRole.Id });
        db.SaveChanges();
    }

    foreach (var user in db.Users.ToList())
    {
        var role = db.Roles.SingleOrDefault(item => item.RoleName == user.Role)
            ?? db.Roles.Single(item => item.RoleName == "Cashier");
        user.Role = role.RoleName;
        if (!db.UserRoles.Any(item => item.UserId == user.Id && item.RoleId == role.Id))
            db.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });
    }
    db.SaveChanges();

    if (app.Environment.IsDevelopment())
    {
        var adminId = db.Users.Where(user => user.Role == "Admin" && user.Status == "Active")
            .Select(user => user.Id).First();
        if (await DevelopmentDataSeeder.SeedIfMissingAsync(db, adminId))
            app.Logger.LogInformation("Seeded development demo data: medicines, stock, purchases, sales, customers, and prescriptions.");
    }
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
