using FieldService.Api.Middleware;
using FieldService.Api.Security;
using FieldService.Application.Exceptions;
using FieldService.Application.Interfaces.Repositories;
using FieldService.Application.Interfaces.Services;
using FieldService.Application.Services;
using FieldService.Domain.Abstractions;
using FieldService.Infrastructure.Authentication;
using FieldService.Infrastructure.Identity;
using FieldService.Infrastructure.Persistence;
using FieldService.Infrastructure.Repositories;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using System.Text;

var builder = WebApplication.CreateBuilder(args);

// validation errors (400) use the same shape as every other error
builder.Services.AddControllers()
    .ConfigureApiBehaviorOptions(options =>
    {
        // Model validation failures aren't exceptions, so hand them to our middleware as one.
        options.InvalidModelStateResponseFactory = context =>
        {
            var errors = context.ModelState
                .Where(entry => entry.Value?.Errors.Count > 0)
                .ToDictionary(
                    entry => entry.Key,
                    entry => entry.Value!.Errors
                        .Select(e => string.IsNullOrWhiteSpace(e.ErrorMessage) ? "Invalid value." : e.ErrorMessage)
                        .ToArray());

            throw new ValidationFailedException(errors);
        };
    });

builder.Services.AddOpenApi(options =>
{
    options.AddDocumentTransformer<BearerSecuritySchemeTransformer>();
});

// Multi-tenancy
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ITenantProvider, TenantProvider>();
builder.Services.AddScoped<ICurrentUser, CurrentUser>();

// Settings
builder.Services.Configure<JwtSettings>(builder.Configuration.GetSection(JwtSettings.SectionName));

// CORS: which browser origins may call the API. In production this stays empty,
// because the frontend and the API are served from the same address.
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                     ?? Array.Empty<string>();

builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy => policy
        .WithOrigins(allowedOrigins)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

// JWT authentication
var jwtSettings = builder.Configuration.GetSection(JwtSettings.SectionName).Get<JwtSettings>()
    ?? throw new InvalidOperationException("The 'Jwt' settings section is missing.");

if (Encoding.UTF8.GetBytes(jwtSettings.Key).Length < 32)
{
    throw new InvalidOperationException("Jwt:Key is missing or shorter than 32 bytes. Set it in User Secrets or an environment variable.");
}

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;   // keep our short claim names: sub, role, company_id

        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwtSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = jwtSettings.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtSettings.Key)),
            ClockSkew = TimeSpan.FromSeconds(30),
            RoleClaimType = "role",
            NameClaimType = "full_name"
        };
    });

// every endpoint requires a logged-in user unless it is marked [AllowAnonymous]
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

builder.Services.AddRateLimiter(RateLimiting.Configure);

// Behind a reverse proxy, the caller's real address and the original http/https arrive in headers.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto;

    // In Docker the proxy is another container, not "localhost", so it has to be trusted explicitly.
    // Only turn this on when the API can be reached ONLY through the proxy, otherwise anyone could fake their address.
    if (builder.Configuration.GetValue<bool>("ForwardedHeaders:TrustAllProxies"))
    {
        options.KnownIPNetworks.Clear();
        options.KnownProxies.Clear();
    }
});

// Database and Identity
builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services
    .AddIdentityCore<ApplicationUser>(options =>
    {
        options.Password.RequiredLength = 8;
        options.User.RequireUniqueEmail = true;
    })
    .AddRoles<ApplicationRole>()
    .AddEntityFrameworkStores<AppDbContext>()
    .AddDefaultTokenProviders();

// Repositories and unit of work
builder.Services.AddScoped<IUnitOfWork, UnitOfWork>();
builder.Services.AddScoped<ICompanyRepository, CompanyRepository>();
builder.Services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
builder.Services.AddScoped<ICustomerRepository, CustomerRepository>();
builder.Services.AddScoped<IWorkerRepository, WorkerRepository>();
builder.Services.AddScoped<ITaskRepository, TaskRepository>();
builder.Services.AddScoped<IUserDirectory, UserDirectory>();
builder.Services.AddScoped<IAdminCompanyRepository, AdminCompanyRepository>();

// Services
builder.Services.AddScoped<IIdentityService, IdentityService>();
builder.Services.AddScoped<ITokenService, JwtTokenService>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<ICustomerService, CustomerService>();
builder.Services.AddScoped<IWorkerService, WorkerService>();
builder.Services.AddScoped<ITaskService, TaskService>();
builder.Services.AddScoped<IDashboardService, DashboardService>();
builder.Services.AddScoped<IAdminService, AdminService>();

var app = builder.Build();

app.UseForwardedHeaders();   // first, so everything after it sees the real address and scheme

app.UseMiddleware<ExceptionHandlingMiddleware>();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();   // the API description must be readable before login

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Field Service API v1");
        options.RoutePrefix = "swagger";          // the UI lives at /swagger
        options.EnablePersistAuthorization();     // keeps your token after a page refresh
    });
}

// In production the proxy handles HTTPS, and the API itself only speaks plain HTTP inside the container.
if (!app.Environment.IsProduction())
{
    app.UseHttpsRedirection();
}

app.UseCors("Frontend");
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.MapControllers();

// Used by Docker and monitoring: "/health" says the app is running, "/health/ready" also checks the database.
app.MapGet("/health", () => Results.Ok(new { status = "ok" })).AllowAnonymous();

app.MapGet("/health/ready", async (AppDbContext db, CancellationToken cancellationToken) =>
        await db.Database.CanConnectAsync(cancellationToken)
            ? Results.Ok(new { status = "ready" })
            : Results.StatusCode(StatusCodes.Status503ServiceUnavailable))
    .AllowAnonymous();

// Applies pending database migrations on startup. Turned on in the deployed environment only.
if (app.Configuration.GetValue<bool>("Database:MigrateOnStartup"))
{
    await MigrateWithRetryAsync(app);
}

await IdentitySeeder.SeedAsync(
    app.Services,
    new AdminSeedOptions(
        app.Configuration["Admin:Email"],
        app.Configuration["Admin:Password"],
        app.Configuration["Admin:FullName"] ?? "Platform Admin"));

app.Run();

// The database container may still be starting when the API starts, so a few retries are allowed.
static async Task MigrateWithRetryAsync(WebApplication app)
{
    for (var attempt = 1; ; attempt++)
    {
        try
        {
            using var scope = app.Services.CreateScope();
            await scope.ServiceProvider.GetRequiredService<AppDbContext>().Database.MigrateAsync();
            return;
        }
        catch (Exception exception) when (attempt < 10)
        {
            app.Logger.LogWarning(
                exception,
                "The database is not ready (attempt {Attempt} of 10). Trying again in 5 seconds.",
                attempt);
            await Task.Delay(TimeSpan.FromSeconds(5));
        }
    }
}