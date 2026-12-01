using System.ComponentModel;
using ModelContextProtocol.Server;
using ReadOnlySqlMcp.Providers;

namespace ReadOnlySqlMcp.Tools;

[McpServerToolType]
public sealed class DatabaseTools(IDatabaseProvider database)
{
    [McpServerTool(Name = "list_tables", ReadOnly = true)]
    [Description("Lists all tables and views the server can read, as schema.name. " +
                 "Call this first to see what data is available.")]
    public async Task<string> ListTablesAsync(CancellationToken cancellationToken)
    {
        var tables = await database.ListTablesAsync(cancellationToken);

        if (tables.Count == 0)
        {
            return "No readable tables found.";
        }

        var lines = tables.Select(t =>
            $"{t.Schema}.{t.Name} ({(t.Type == "VIEW" ? "view" : "table")})");

        return string.Join(Environment.NewLine, lines);
    }
}