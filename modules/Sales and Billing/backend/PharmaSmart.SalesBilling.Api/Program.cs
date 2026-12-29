using Microsoft.EntityFrameworkCore;
using PharmaSmart.SalesBilling.Api.Data;
var b=WebApplication.CreateBuilder(args);
b.Services.AddControllers(); b.Services.AddEndpointsApiExplorer(); b.Services.AddSwaggerGen();
b.Services.AddDbContext<SalesDbContext>(o=>o.UseSqlite("Data Source=pharmasmart-sales.db"));
b.Services.AddCors(o=>o.AddPolicy("React",p=>p.WithOrigins("http://localhost:5173").AllowAnyHeader().AllowAnyMethod()));
var app=b.Build();
using(var s=app.Services.CreateScope()){var db=s.ServiceProvider.GetRequiredService<SalesDbContext>();db.Database.EnsureCreated();await Seeder.Seed(db);}
if(app.Environment.IsDevelopment()){app.UseSwagger();app.UseSwaggerUI();}
app.UseCors("React");app.MapControllers();app.MapGet("/",()=> "PharmaSmart Sales & Billing API running");app.Run();
