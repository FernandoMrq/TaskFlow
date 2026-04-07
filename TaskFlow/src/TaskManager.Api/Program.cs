using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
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
});

builder.Services.AddTaskFlowApplication();
builder.Services.AddTaskFlowInfrastructure(builder.Configuration);

var jwtOptions = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>()
    ?? throw new InvalidOperationException("Jwt configuration section is required.");

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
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
    });

builder.Services.AddAuthorization();

var clusterId = builder.Configuration["Orleans:ClusterId"] ?? "TaskFlow";
var serviceId = builder.Configuration["Orleans:ServiceId"] ?? "TaskFlow";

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
    app.MapGet("/", () => Results.Redirect("/swagger")).ExcludeFromDescription();
}
else
{
    app.UseHttpsRedirection();
}

app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.Run();
