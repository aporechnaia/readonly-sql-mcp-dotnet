using System.ComponentModel;
using System.Text;
using ModelContextProtocol;
using ModelContextProtocol.Server;
using ReadOnlySqlMcp.Providers;
using ReadOnlySqlMcp.Services;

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

    [McpServerTool(Name = "describe_table", ReadOnly = true)]
    [Description("Describes the columns of a table: name, type, nullability, default value, " +
                 "primary key and foreign key references. Use it before writing a query " +
                 "to get exact column names and to see how tables are related.")]
    public async Task<string> DescribeTableAsync(
        [Description("Table name, optionally with schema: 'orders' or 'public.orders'.")]
        string table,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(table))
        {
            throw new McpException("Table name is required.");
        }

        var parts = table.Trim().Split('.', 2);
        var schema = parts.Length == 2 ? parts[0] : null;
        var name = parts[^1];

        var columns = await database.DescribeTableAsync(schema, name, cancellationToken)
            ?? throw new McpException(
                $"Table '{table}' was not found or is not readable. " +
                "Call list_tables to see available tables.");

        var result = new StringBuilder();
        result.AppendLine($"Table {table}:");

        foreach (var c in columns)
        {
            var details = new List<string> { c.DataType };
            details.Add(c.IsNullable ? "nullable" : "not null");
            if (c.IsPrimaryKey) details.Add("primary key");
            if (c.References is not null) details.Add($"references {c.References}");
            if (c.DefaultValue is not null) details.Add($"default {c.DefaultValue}");

            result.AppendLine($"- {c.Name}: {string.Join(", ", details)}");
        }

        return result.ToString();
    }

    [McpServerTool(Name = "run_query", ReadOnly = true)]
    [Description("Runs one read-only SQL query (PostgreSQL dialect) and returns the result as a table. " +
                 "Only reading is allowed: writes, schema changes and multiple statements are rejected. " +
                 "Queries have a time limit and results are cut to a maximum number of rows, " +
                 "so prefer WHERE, aggregates (COUNT, SUM, AVG) and LIMIT over fetching whole tables. " +
                 "Call describe_table first to get exact column names.")]
    public async Task<string> RunQueryAsync(
        [Description("A single SQL query, for example: " +
                     "SELECT full_name, country FROM customers WHERE country = 'USA'")]
        string sql,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await database.RunQueryAsync(sql, cancellationToken);
            return ResultFormatter.Format(result);
        }
        catch (QueryException ex)
        {
            throw new McpException(ex.Message, ex);
        }
    }
}