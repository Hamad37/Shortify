using Microsoft.EntityFrameworkCore;
using Shortify.DAL;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Shortify")
        ?? throw new InvalidOperationException("Configure ConnectionStrings:Shortify in User Secrets.")));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.Run();

// Expose the entry point to WebApplicationFactory.
public partial class Program { }
