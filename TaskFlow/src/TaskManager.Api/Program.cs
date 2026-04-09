// ============================================================================
// TaskFlow API — Composition Root
// ----------------------------------------------------------------------------
// Co-hosts the Orleans silo and ASP.NET Core Web API in a single process.
//
// Stack:
//   - .NET 8 + ASP.NET MVC controllers (no Minimal API per project constraints)
//   - Orleans 10 (silo + streams + ADO.NET persistence/clustering)
//   - SQL Server via Microsoft.Data.SqlClient (no EF, no Dapper)
//   - JWT Bearer authentication (manual claims; no ASP.NET Identity)
//
// Persistence strategy (dual-write):
//   - Orleans grain state → OrleansStorage table (fast activation, single-writer per task)
//   - Application data    → users + tasks tables (queryability + FK integrity)
//   - Domain events       → task_event_log (SQL append in dispatcher) + Orleans streams (MemoryStreams in dev)
//
// In production, stream transport would typically move to durable providers (e.g. Azure).
// ============================================================================

using System.Reflection;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using TaskManager.Api.Extensions;
using TaskManager.Api.Middleware;
using TaskManager.Application;
using TaskManager.Infrastructure;
using TaskManager.Infrastructure.Persistence;
using TaskManager.Infrastructure.Security;

var builder = WebApplication.CreateBuilder(args);

// Without a launch profile, Kestrel defaults to :5000/:5001 — align with launchSettings "http" and TaskManager.Api.http.
if (builder.Environment.IsDevelopment()
    && string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("ASPNETCORE_URLS")))
{
    builder.WebHost.UseUrls("http://127.0.0.1:5278");
}

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "TaskFlow API",
        Version = "v1"
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "JWT Bearer token"
    });
    options.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme
            {
                Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
            },
            Array.Empty<string>()
        }
    });

    var apiXml = Path.Combine(
        AppContext.BaseDirectory,
        $"{Assembly.GetExecutingAssembly().GetName().Name}.xml");
    if (File.Exists(apiXml))
    {
        options.IncludeXmlComments(apiXml, includeControllerXmlComments: true);
    }
});

// Application and infrastructure registrations (repositories, dispatchers, Orleans client wiring).
builder.Services.AddTaskFlowApplication();
builder.Services.AddTaskFlowInfrastructure(builder.Configuration);

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Jwt configuration section is required.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        // Preserve JWT `sub` on ClaimsPrincipal (otherwise mapped to NameIdentifier and `sub` lookup fails).
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtOptions.Issuer,
            ValidAudience = jwtOptions.Audience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtOptions.SigningKey))
        };

        options.Events = new JwtBearerEvents
        {
            OnChallenge = async context =>
            {
                context.HandleResponse();
                var http = context.HttpContext;
                var problem = ProblemDetailsHttp.Create(
                    http,
                    StatusCodes.Status401Unauthorized,
                    "Unauthorized",
                    "Authentication required.");
                await http.WriteProblemDetailsAsync(problem, http.RequestAborted).ConfigureAwait(false);
            }
        };
    });

builder.Services.AddAuthorization();

const string frontendCorsPolicy = "Frontend";
var corsOrigins = builder.Configuration.GetSection("Cors:Origins").Get<string[]>();
if (corsOrigins is null || corsOrigins.Length == 0)
{
    corsOrigins = new[] { "http://localhost:4200" };
}

builder.Services.AddCors(options =>
{
    options.AddPolicy(
        frontendCorsPolicy,
        policy => policy
            .WithOrigins(corsOrigins)
            .AllowAnyHeader()
            .AllowAnyMethod());
});

var clusterId = builder.Configuration["Orleans:ClusterId"] ?? "TaskFlow";
var serviceId = builder.Configuration["Orleans:ServiceId"] ?? "TaskFlow";

// Silo runs in-process with Kestrel: grains and streams share the same process as HTTP.
builder.Host.UseOrleans((context, siloBuilder) =>
{
    if (context.HostingEnvironment.IsEnvironment("Testing"))
    {
        siloBuilder
            .UseLocalhostClustering()
            .AddMemoryGrainStorage("Default")
            .AddMemoryGrainStorage("PubSubStore")
            .AddMemoryStreams("TaskEventStream");
        return;
    }

    var connectionString = context.Configuration.GetConnectionString("SqlServer")
        ?? throw new InvalidOperationException("ConnectionStrings:SqlServer is required for Orleans.");

    siloBuilder.Configure<Orleans.Configuration.ClusterOptions>(options =>
    {
        options.ClusterId = clusterId;
        options.ServiceId = serviceId;
    });

    // Development: in-process membership avoids stale SQL membership rows on every restart
    // (same IP:port + new silo generation was causing dead-silo routing / MemoryStream queue errors).
    if (context.HostingEnvironment.IsDevelopment())
    {
        siloBuilder
            .UseLocalhostClustering()
            .ConfigureEndpoints(
                siloPort: 11_111,
                gatewayPort: 30_000,
                listenOnAnyHostAddress: true);
    }
    else
    {
        siloBuilder.UseAdoNetClustering(o =>
        {
            o.Invariant = "Microsoft.Data.SqlClient";
            o.ConnectionString = connectionString;
        })
        .ConfigureEndpoints(
            siloPort: 11_111,
            gatewayPort: 30_000,
            listenOnAnyHostAddress: true);
    }

    siloBuilder
        .AddAdoNetGrainStorage("Default", o =>
        {
            o.Invariant = "Microsoft.Data.SqlClient";
            o.ConnectionString = connectionString;
        })
        .AddMemoryGrainStorage("PubSubStore")
        .AddMemoryStreams("TaskEventStream");
});

var app = builder.Build();

app.UseMiddleware<ExceptionMiddleware>();

// Apply versioned SQL scripts for application tables (users, tasks, event log) — separate from Orleans system tables.
if (!app.Environment.IsEnvironment("Testing"))
{
    await using (var scope = app.Services.CreateAsyncScope())
    {
        var migrator = scope.ServiceProvider.GetRequiredService<SqlServerDatabaseMigrator>();
        await migrator.MigrateAsync().ConfigureAwait(false);
    }
}

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else if (!app.Environment.IsEnvironment("Testing"))
{
    app.UseHttpsRedirection();
}

app.UseRouting();
app.UseCors(frontendCorsPolicy);
app.UseAuthentication();
app.UseAuthorization();

if (app.Environment.IsDevelopment())
{
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}

app.MapControllers();
app.Run();
