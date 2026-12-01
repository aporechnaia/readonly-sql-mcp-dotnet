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

var provider = (builder.Configuration["Mcp:Provider"] ?? "postgres").ToLowerInvariant();

switch (provider)
{
	case "postgres":
		builder.Services.AddSingleton(NpgsqlDataSource.Create(RequiredConnectionString("Postgres")));
		builder.Services.AddSingleton<IDatabaseProvider, PostgresProvider>();
		break;

	case "sqlserver":
		var sqlServerConnectionString = RequiredConnectionString("SqlServer");
		builder.Services.AddSingleton<IDatabaseProvider>(services =>
			ActivatorUtilities.CreateInstance<SqlServerProvider>(services, sqlServerConnectionString));
		break;

	default:
		throw new InvalidOperationException(
			$"Unknown Mcp:Provider '{provider}'. Use 'postgres' or 'sqlserver'.");
}

string RequiredConnectionString(string name) =>
	builder.Configuration.GetConnectionString(name)
	?? throw new InvalidOperationException(
		$"Connection string '{name}' is not set. " +
		$"Use 'dotnet user-secrets' or the ConnectionStrings__{name} environment variable.");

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