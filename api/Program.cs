using System.Net;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Hms.Api.Data;
using Hms.Api.Endpoints;
using Hms.Api.Security;
using Microsoft.AspNetCore.Authentication.BearerToken;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var config = builder.Configuration;

builder.Services.AddDbContext<HmsDb>(o => o.UseSqlite(config.GetConnectionString("Hms") ?? "Data Source=hms.db"));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<SignInGuard>();
builder.Services.AddSingleton<IPasswordHasher<Employee>, PasswordHasher<Employee>>();
builder.Services.AddSingleton<IPasswordHasher<Patient>, PasswordHasher<Patient>>();

// Sign-in tokens are encrypted with ASP.NET Data Protection keys. Keep them on a volume in
// production, or every restart signs everyone out.
if (config["Hms:KeysPath"] is { Length: > 0 } keysPath)
    builder.Services.AddDataProtection().PersistKeysToFileSystem(new DirectoryInfo(keysPath)).SetApplicationName("hms-api");

builder.Services.AddAuthentication(BearerTokenDefaults.AuthenticationScheme)
    .AddBearerToken(o => o.BearerTokenExpiration = TimeSpan.FromMinutes(config.GetValue("Hms:TokenMinutes", 60)));
builder.Services.AddAuthorizationBuilder()
    .AddPolicy(Policies.Patient, p => p.RequireClaim(HmsClaims.Kind, HmsClaims.Patient))
    .AddPolicy(Policies.Staff, p => p.RequireClaim(HmsClaims.Kind, HmsClaims.Staff))
    .AddPolicy(Policies.Admin, p => p.RequireClaim(HmsClaims.Kind, HmsClaims.Staff).RequireRole(nameof(StaffRole.Admin)))
    .AddPolicy(Policies.IssueAccessCodes, p => p.RequireClaim(HmsClaims.Kind, HmsClaims.Staff)
        .RequireRole(nameof(StaffRole.Admin), nameof(StaffRole.Reception)));

// Sign-in limits count per client address. When the web client (or a reverse proxy) sits in
// front, list its address in Hms:TrustedProxies so the visitor's own address is used instead.
// Nobody else can set X-Forwarded-For. (With an empty list the forwarded-headers middleware
// would trust everyone, so it is only switched on when at least one address is listed.)
var trustedProxies = (config.GetSection("Hms:TrustedProxies").Get<string[]>() ?? []).Select(IPAddress.Parse).ToList();
builder.Services.Configure<ForwardedHeadersOptions>(o =>
{
    o.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;
    o.KnownIPNetworks.Clear();
    o.KnownProxies.Clear();
    trustedProxies.ForEach(o.KnownProxies.Add);
});

builder.Services.AddRateLimiter(o =>
{
    o.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    o.AddPolicy(AuthEndpoints.RateLimitPolicy, context => RateLimitPartition.GetFixedWindowLimiter(
        context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
        _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = config.GetValue("Hms:SignInsPerMinute", 20),
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
        }));
});

builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(o => o.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddOpenApi();
builder.Services.AddHealthChecks().AddDbContextCheck<HmsDb>();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<HmsDb>();
    db.Database.Migrate();
    if (config.GetValue("Hms:SeedDemoData", false))
        DemoData.Seed(db,
            scope.ServiceProvider.GetRequiredService<IPasswordHasher<Employee>>(),
            scope.ServiceProvider.GetRequiredService<IPasswordHasher<Patient>>(),
            DateOnly.FromDateTime(DateTime.UtcNow));
}

if (trustedProxies.Count > 0) app.UseForwardedHeaders();
app.UseExceptionHandler();
app.UseStatusCodePages();
app.UseSecurityHeaders();
if (!app.Environment.IsDevelopment()) app.UseHsts();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment()) app.MapOpenApi();
app.MapHealthChecks("/health");
app.MapGet("/", () => TypedResults.Ok(new { name = "Hospital Management System API", health = "/health" })).ExcludeFromDescription();
app.MapAuth();
app.MapPatient();
app.MapStaff();

app.Run();

public partial class Program;
