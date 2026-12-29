using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using PharmaSmart.Api.Data;
using PharmaSmart.Api.Services;
using Microsoft.AspNetCore.Identity;
using PharmaSmart.Api.Models;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

var key = config["Jwt:Key"];
if (string.IsNullOrEmpty(key) || Encoding.UTF8.GetByteCount(key) < 32)
    throw new InvalidOperationException("Set Jwt:Key to at least 32 characters (env var Jwt__Key).");

builder.Services.AddControllers();
builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(config.GetConnectionString("Default")));
builder.Services.AddScoped<TokenService>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(o => o.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = config["Jwt:Issuer"],
        ValidAudience = config["Jwt:Audience"],
        IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)),
        ValidateIssuerSigningKey = true,
        ClockSkew = TimeSpan.FromMinutes(1)
    });
builder.Services.AddAuthorization();

// Slows down password guessing: 10 auth requests per minute per IP
builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
        ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 10, Window = TimeSpan.FromMinutes(1) }));
});

var app = builder.Build();

// EnsureCreated does not add tables or columns to an existing SQLite database.
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();
    db.Database.ExecuteSqlRaw("""
        CREATE TABLE IF NOT EXISTS "Medicines" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_Medicines" PRIMARY KEY AUTOINCREMENT,
            "Name" TEXT NOT NULL,
            "GenericName" TEXT NULL,
            "Category" TEXT NULL,
            "BrandName" TEXT NULL,
            "Manufacturer" TEXT NULL,
            "CategoryId" INTEGER NOT NULL DEFAULT 1,
            "ManufacturerId" INTEGER NULL,
            "Strength" TEXT NOT NULL DEFAULT '',
            "DosageForm" TEXT NOT NULL DEFAULT '',
            "Schedule" TEXT NOT NULL DEFAULT 'OTC',
            "Barcode" TEXT NULL,
            "ProductCode" TEXT NULL,
            "ReorderLevel" TEXT NOT NULL DEFAULT '0',
            "UnitPrice" TEXT NOT NULL DEFAULT '0',
            "RequiresPrescription" INTEGER NOT NULL DEFAULT 0,
            "Description" TEXT NULL,
            "CreatedAt" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP,
            "UpdatedAt" TEXT NOT NULL DEFAULT CURRENT_TIMESTAMP
        );
        CREATE TABLE IF NOT EXISTS "MedicineCategories" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_MedicineCategories" PRIMARY KEY AUTOINCREMENT,
            "Name" TEXT NOT NULL,
            "Description" TEXT NULL,
            "IsActive" INTEGER NOT NULL
        );
        CREATE TABLE IF NOT EXISTS "Manufacturers" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_Manufacturers" PRIMARY KEY AUTOINCREMENT,
            "Name" TEXT NOT NULL,
            "ContactPerson" TEXT NULL,
            "Phone" TEXT NULL,
            "Email" TEXT NULL,
            "Address" TEXT NULL,
            "IsActive" INTEGER NOT NULL
        );
        CREATE TABLE IF NOT EXISTS "ActiveIngredients" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_ActiveIngredients" PRIMARY KEY AUTOINCREMENT,
            "Name" TEXT NOT NULL,
            "Description" TEXT NULL
        );
        CREATE TABLE IF NOT EXISTS "MedicineUnits" (
            "Id" INTEGER NOT NULL CONSTRAINT "PK_MedicineUnits" PRIMARY KEY AUTOINCREMENT,
            "Name" TEXT NOT NULL,
            "Abbreviation" TEXT NULL,
            "Description" TEXT NULL,
            "IsActive" INTEGER NOT NULL
        );
        CREATE TABLE IF NOT EXISTS "MedicineIngredients" (
            "MedicineId" INTEGER NOT NULL,
            "ActiveIngredientId" INTEGER NOT NULL,
            "Strength" TEXT NOT NULL,
            "StrengthUnit" TEXT NOT NULL,
            CONSTRAINT "PK_MedicineIngredients" PRIMARY KEY ("MedicineId", "ActiveIngredientId"),
            CONSTRAINT "FK_MedicineIngredients_Medicines_MedicineId" FOREIGN KEY ("MedicineId") REFERENCES "Medicines" ("Id") ON DELETE CASCADE,
            CONSTRAINT "FK_MedicineIngredients_ActiveIngredients_ActiveIngredientId" FOREIGN KEY ("ActiveIngredientId") REFERENCES "ActiveIngredients" ("Id") ON DELETE RESTRICT
        );
        CREATE TABLE IF NOT EXISTS "MedicineUnitMappings" (
            "MedicineId" INTEGER NOT NULL,
            "MedicineUnitId" INTEGER NOT NULL,
            "ConversionFactor" TEXT NOT NULL,
            "Price" TEXT NOT NULL,
            "IsBaseUnit" INTEGER NOT NULL,
            "IsSellable" INTEGER NOT NULL,
            CONSTRAINT "PK_MedicineUnitMappings" PRIMARY KEY ("MedicineId", "MedicineUnitId"),
            CONSTRAINT "FK_MedicineUnitMappings_Medicines_MedicineId" FOREIGN KEY ("MedicineId") REFERENCES "Medicines" ("Id") ON DELETE CASCADE,
            CONSTRAINT "FK_MedicineUnitMappings_MedicineUnits_MedicineUnitId" FOREIGN KEY ("MedicineUnitId") REFERENCES "MedicineUnits" ("Id") ON DELETE RESTRICT
        );
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_MedicineCategories_Name" ON "MedicineCategories" ("Name");
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_Manufacturers_Name" ON "Manufacturers" ("Name");
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_ActiveIngredients_Name" ON "ActiveIngredients" ("Name");
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_MedicineUnits_Name" ON "MedicineUnits" ("Name");
        """);

    EnsureColumn(db, "CategoryId");
    EnsureColumn(db, "ManufacturerId");
    EnsureColumn(db, "Schedule");
    EnsureColumn(db, "Barcode");
    EnsureColumn(db, "ProductCode");
    EnsureColumn(db, "ReorderLevel");

    db.Database.ExecuteSqlRaw("""
        INSERT OR IGNORE INTO "MedicineCategories" ("Name", "Description", "IsActive")
        VALUES ('Uncategorized', NULL, 1);
        INSERT OR IGNORE INTO "MedicineCategories" ("Name", "Description", "IsActive")
        SELECT TRIM("Category"), NULL, 1 FROM "Medicines"
        WHERE "Category" IS NOT NULL AND TRIM("Category") <> '';
        INSERT OR IGNORE INTO "Manufacturers" ("Name", "ContactPerson", "Phone", "Email", "Address", "IsActive")
        SELECT TRIM("Manufacturer"), NULL, NULL, NULL, NULL, 1 FROM "Medicines"
        WHERE "Manufacturer" IS NOT NULL AND TRIM("Manufacturer") <> '';
        UPDATE "Medicines" SET "CategoryId" = COALESCE(
            (SELECT "Id" FROM "MedicineCategories" WHERE "Name" = TRIM("Medicines"."Category") LIMIT 1),
            (SELECT "Id" FROM "MedicineCategories" WHERE "Name" = 'Uncategorized'));
        UPDATE "Medicines" SET "ManufacturerId" =
            (SELECT "Id" FROM "Manufacturers" WHERE "Name" = TRIM("Medicines"."Manufacturer") LIMIT 1)
        WHERE "Manufacturer" IS NOT NULL AND TRIM("Manufacturer") <> '';
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_Medicines_Barcode" ON "Medicines" ("Barcode");
        CREATE UNIQUE INDEX IF NOT EXISTS "IX_Medicines_ProductCode" ON "Medicines" ("ProductCode");
        """);

    if (app.Environment.IsDevelopment() && !db.Users.Any(u => u.Email == "admin@pharmasmart.local"))
    {
        var admin = new User { FullName = "Admin", Email = "admin@pharmasmart.local", Role = "Admin" };
        admin.PasswordHash = new PasswordHasher<User>().HashPassword(admin, "Admin@12345");
        db.Users.Add(admin);
        db.SaveChanges();
    }
}

app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();

static void EnsureColumn(AppDbContext db, string columnName)
{
    var alterStatement = columnName switch
    {
        "CategoryId" => "ALTER TABLE \"Medicines\" ADD COLUMN \"CategoryId\" INTEGER NOT NULL DEFAULT 1;",
        "ManufacturerId" => "ALTER TABLE \"Medicines\" ADD COLUMN \"ManufacturerId\" INTEGER NULL;",
        "Schedule" => "ALTER TABLE \"Medicines\" ADD COLUMN \"Schedule\" TEXT NOT NULL DEFAULT 'OTC';",
        "Barcode" => "ALTER TABLE \"Medicines\" ADD COLUMN \"Barcode\" TEXT NULL;",
        "ProductCode" => "ALTER TABLE \"Medicines\" ADD COLUMN \"ProductCode\" TEXT NULL;",
        "ReorderLevel" => "ALTER TABLE \"Medicines\" ADD COLUMN \"ReorderLevel\" TEXT NOT NULL DEFAULT '0';",
        _ => throw new ArgumentOutOfRangeException(nameof(columnName))
    };
    var connection = db.Database.GetDbConnection();
    var wasOpen = connection.State == System.Data.ConnectionState.Open;
    if (!wasOpen)
        connection.Open();

    try
    {
        var exists = false;
        using (var command = connection.CreateCommand())
        {
            command.CommandText = "PRAGMA table_info(\"Medicines\");";
            using var reader = command.ExecuteReader();
            while (reader.Read())
            {
                if (string.Equals(reader.GetString(1), columnName, StringComparison.OrdinalIgnoreCase))
                {
                    exists = true;
                    break;
                }
            }
        }

        if (!exists)
            db.Database.ExecuteSqlRaw(alterStatement);
    }
    finally
    {
        if (!wasOpen)
            connection.Close();
    }
}
