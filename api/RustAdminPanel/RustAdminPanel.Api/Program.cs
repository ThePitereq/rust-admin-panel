using System.Security.Claims;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using RustAdminPanel.Api.Auth;
using RustAdminPanel.Api.Controllers;
using RustAdminPanel.Infrastructure;
using RustAdminPanel.Infrastructure.Persistence;
using Serilog;
using Serilog.Events;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);
builder.Host.UseSerilog((context, loggerConfig) => loggerConfig
    .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
    .MinimumLevel.Override("Microsoft.EntityFrameworkCore.Database.Command", LogEventLevel.Warning)
    .MinimumLevel.Override("System.Net.Http.HttpClient", LogEventLevel.Warning)
    .ReadFrom.Configuration(context.Configuration)
    .WriteTo.Console());
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddControllers();
builder.Services.AddScoped<ApiKeyAuthFilter>();
builder.Services.AddSingleton<JwtTokenService>();
string jwtKey = builder.Configuration["Jwt:Key"] ?? throw new InvalidOperationException("no Jwt:Key in config");
builder.Services.AddMemoryCache();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new()
        {
            ValidateIssuer = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidateAudience = true,
            ValidAudience = builder.Configuration["Jwt:Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            RoleClaimType = ClaimTypes.Role
        };
    })
    .AddCookie(SteamAuthController.ExternalScheme, o =>
     {
         o.Cookie.Name = "rp_external";
         o.Cookie.SameSite = SameSiteMode.Lax;
         o.Cookie.HttpOnly = true;
         o.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
         o.ExpireTimeSpan = TimeSpan.FromMinutes(5);
     })
     .AddSteam(o =>
     {
         o.SignInScheme = SteamAuthController.ExternalScheme;
         o.CallbackPath = "/api/auth/steam/signin";
         o.Events.OnRemoteFailure = context =>
         {
             string frontend = builder.Configuration["Frontend:BaseUrl"]!.TrimEnd('/');
             context.Response.Redirect($"{frontend}/?error=steam");
             context.HandleResponse();
             return Task.CompletedTask;
         };
    });
builder.Services.AddAuthorization();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = null;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
    foreach (string network in builder.Configuration.GetSection("ForwardedHeaders:KnownNetworks").Get<string[]>() ?? [])
        options.KnownIPNetworks.Add(System.Net.IPNetwork.Parse(network));
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.GlobalLimiter = PartitionedRateLimiter.Create<HttpContext, string>(httpContext => httpContext.Request.Path.StartsWithSegments("/api/map") || httpContext.Request.Path.StartsWithSegments("/api/chat") ? RateLimitPartition.GetFixedWindowLimiter(httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions { PermitLimit = 300, Window = TimeSpan.FromSeconds(10), QueueLimit = 0 }) : RateLimitPartition.GetNoLimiter(string.Empty));
    options.AddPolicy("chat", httpContext => RateLimitPartition.GetFixedWindowLimiter(
        httpContext.User.FindFirst("sub")?.Value ?? httpContext.User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value ?? "unknown",
        _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromSeconds(10), QueueLimit = 0 }));
    options.AddPolicy("login", httpContext => RateLimitPartition.GetFixedWindowLimiter(httpContext.Connection.RemoteIpAddress?.ToString() ?? "unknown", _ => new FixedWindowRateLimiterOptions { PermitLimit = 5, Window = TimeSpan.FromMinutes(1), QueueLimit = 0 }));
});
builder.Services.AddOutputCache(options => options.AddPolicy("live", policy => policy.Expire(TimeSpan.FromSeconds(2))));
builder.Services.AddHealthChecks();
builder.Services.AddOpenApi();
WebApplication app = builder.Build();
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    using IServiceScope scope = app.Services.CreateScope();
    scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.Migrate();
}
app.UseForwardedHeaders();
if (app.Environment.IsDevelopment())
    app.MapOpenApi();
app.UseSerilogRequestLogging(options => options.GetLevel = (context, _, error) =>
{
    if (error is not null || context.Response.StatusCode >= 500) return LogEventLevel.Error;
    PathString path = context.Request.Path;
    bool routine = context.Response.StatusCode < 400 && (path.StartsWithSegments("/api/ingest") || path.StartsWithSegments("/api/health") || (HttpMethods.IsGet(context.Request.Method) && (path.StartsWithSegments("/api/map") || path.StartsWithSegments("/api/chat") || path.StartsWithSegments("/api/assets"))));
    return routine ? LogEventLevel.Verbose : LogEventLevel.Information;
});
app.UseAuthentication();
app.UseAuthorization();
app.UseRateLimiter();
app.UseOutputCache();
app.MapControllers();
app.MapHealthChecks("/api/health");
app.Run();

public partial class Program { }