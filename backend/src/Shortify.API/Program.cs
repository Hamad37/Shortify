using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.RateLimiting;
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
builder.Services.AddScoped<ILinkManagementService, LinkManagementService>();
builder.Services.AddScoped<IAnalyticsService, AnalyticsService>();
var limits = builder.Configuration.GetRequiredSection("RateLimiting");
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, _) =>
    {
        if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retry))
            context.HttpContext.Response.Headers.RetryAfter =
                Math.Ceiling(retry.TotalSeconds).ToString(CultureInfo.InvariantCulture);
        await Results.Problem(statusCode: 429, title: "Too many requests. Try again later.")
            .ExecuteAsync(context.HttpContext);
    };

    foreach (var policy in new[] { "Creation", "Management", "Redirect" })
    {
        var limit = limits.GetValue<int>(policy);
        var seconds = limits.GetValue<int>("WindowSeconds");
        if (limit < 1 || seconds < 1)
            throw new InvalidOperationException("Rate limits and window duration must be positive.");

        options.AddPolicy(policy, context => RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "local",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = limit,
                Window = TimeSpan.FromSeconds(seconds)
            }));
    }
});
builder.Services.AddExceptionHandler<ApiExceptionHandler>();
builder.Services.AddProblemDetails();
builder.Services.AddControllers().AddJsonOptions(options =>
{
    options.AllowInputFormatterExceptionMessages = false;
    options.JsonSerializerOptions.Converters.Add(new Shortify.API.OffsetDateTimeConverter());
});
builder.Services.AddOpenApi();
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("Shortify")
        ?? throw new InvalidOperationException("Configure ConnectionStrings:Shortify in User Secrets.")));

var app = builder.Build();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseRouting();
app.UseRateLimiter();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.Run();

// Expose the entry point to WebApplicationFactory.
public partial class Program { }
