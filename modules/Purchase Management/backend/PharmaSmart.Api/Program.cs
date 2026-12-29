using Microsoft.EntityFrameworkCore;
using PharmaSmart.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddDbContext<PurchaseDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("PurchaseDb")
        ?? "Data Source=pharmasmart-purchase.db"));
builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactApp", policy =>
        policy.WithOrigins("http://localhost:5173", "http://127.0.0.1:5173")
              .AllowAnyHeader().AllowAnyMethod());
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PurchaseDbContext>();
    db.Database.EnsureCreated();
    await DbSeeder.SeedAsync(db);
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("ReactApp");
app.MapControllers();
app.MapGet("/", () => Results.Ok(new { app = "PharmaSmart Purchase Management API", status = "Running" }));
app.Run();
