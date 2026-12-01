using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Npgsql;
using ReadOnlySqlMcp;
using ReadOnlySqlMcp.Providers;

AppContext.SetSwitch("Npgsql.EnableSqlRewriting", false);

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddUserSecrets<Program>(optional: true);
builder.Configuration.AddEnvironmentVariables();

builder.Logging.AddConsole(options =>
{
    options.LogToStandardErrorThreshold = LogLevel.Trace;
});

var connectionString = builder.Configuration.GetConnectionString("Postgres")
    ?? throw new InvalidOperationException(
        "Connection string 'Postgres' is not set. " +
        "Use 'dotnet user-secrets' or the ConnectionStrings__Postgres environment variable.");

builder.Services.AddSingleton(NpgsqlDataSource.Create(connectionString));
builder.Services.AddSingleton<IDatabaseProvider, PostgresProvider>();

builder.Services.AddOptions<QueryOptions>()
    .Bind(builder.Configuration.GetSection(QueryOptions.SectionName))
    .Validate(o => o.QueryTimeoutSeconds > 0 && o.MaxRows > 0 && o.MaxQueryLength > 0,
              "Mcp limits must be positive numbers.")
    .ValidateOnStart();

builder.Services
    .AddMcpServer()
    .WithStdioServerTransport()
    .WithToolsFromAssembly();

await builder.Build().RunAsync();