using TaskManager.Infrastructure;
using TaskManager.Infrastructure.Persistence;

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
    options.SwaggerDoc("v1", new Microsoft.OpenApi.Models.OpenApiInfo
    {
        Title = "TaskFlow API",
        Version = "v1"
    });
});

builder.Services.AddTaskFlowInfrastructure(builder.Configuration);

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

    siloBuilder
        .Configure<Orleans.Configuration.ClusterOptions>(options =>
        {
            options.ClusterId = clusterId;
            options.ServiceId = serviceId;
        })
        .UseAdoNetClustering(o =>
        {
            o.Invariant = "Microsoft.Data.SqlClient";
            o.ConnectionString = connectionString;
        })
        .ConfigureEndpoints(
            siloPort: 11_111,
            gatewayPort: 30_000,
            listenOnAnyHostAddress: true)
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
app.UseAuthorization();
app.MapControllers();
app.Run();
