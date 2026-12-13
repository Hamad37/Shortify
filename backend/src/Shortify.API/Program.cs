using Microsoft.EntityFrameworkCore;
using Shortify.API.Middleware;
using Shortify.BLL.Services;
using Shortify.BLL.Validation;
using Shortify.DAL;

var builder = WebApplication.CreateBuilder(args);

var baseUrl = builder.Configuration["PublicBaseUrl"];
if (!LinkRules.IsHttpUrl(baseUrl) || baseUrl!.Contains('?') || baseUrl.Contains('#'))
    throw new InvalidOperationException("Configure PublicBaseUrl with an absolute HTTP(S) base address.");

builder.Services.AddSingleton(new Uri(baseUrl.TrimEnd('/') + "/"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IShortCodeGenerator, ShortCodeGenerator>();
builder.Services.AddScoped<ILinkService, LinkService>();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers().AddJsonOptions(options =>
    options.AllowInputFormatterExceptionMessages = false);
builder.Services.AddOpenApi();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Shortify")
        ?? throw new InvalidOperationException("Configure ConnectionStrings:Shortify in User Secrets.")));

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.Run();

// Expose the entry point to WebApplicationFactory.
public partial class Program { }
