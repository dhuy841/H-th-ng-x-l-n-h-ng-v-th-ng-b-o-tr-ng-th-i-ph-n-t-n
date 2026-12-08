using MassTransit;
using Microsoft.EntityFrameworkCore;
using Order.API.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.WithOrigins("http://localhost:5001").AllowAnyHeader().AllowAnyMethod()));

// Lưu database thành file orders.db ở thư mục gốc
var dbPath = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "orders.db"));
builder.Services.AddDbContext<OrderDbContext>(o => o.UseSqlite($"Data Source={dbPath}"));

builder.Services.AddMassTransit(x =>
{
    x.UsingRabbitMq((ctx, cfg) => cfg.Host("localhost"));
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    scope.ServiceProvider.GetRequiredService<OrderDbContext>().Database.EnsureCreated();
}

app.UseSwagger();
app.UseSwaggerUI();
app.UseDefaultFiles();
app.UseStaticFiles();
app.UseCors();
app.MapControllers();
app.Run("http://localhost:5001");