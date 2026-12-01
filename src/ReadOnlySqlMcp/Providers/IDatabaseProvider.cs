namespace ReadOnlySqlMcp.Providers;

/// <summary>
/// A table or view the server can read.
/// </summary>
public sealed record TableInfo(string Schema, string Name, string Type);

/// <summary>
/// One column of a table.
/// </summary>
public sealed record ColumnInfo(
    string Name,
    string DataType,
    bool IsNullable,
    string? DefaultValue,
    bool IsPrimaryKey,
    string? References);

/// <summary>Result of a read-only query.</summary>
/// <param name="Columns">Column names in result order.</param>
/// <param name="Rows">Row values; null means SQL NULL.</param>
/// <param name="Truncated">True if the query returned more rows than the limit.</param>
public sealed record QueryResult(
    IReadOnlyList<string> Columns,
    IReadOnlyList<object?[]> Rows,
    bool Truncated);

/// <summary>
/// Read-only access to a database. One implementation per database engine.
/// </summary>
public interface IDatabaseProvider
{
    /// <summary>
    /// Database engine name shown to the client, for example "PostgreSQL".
    /// </summary>
    string EngineName { get; }

    Task<IReadOnlyList<TableInfo>> ListTablesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Returns the columns of a table, or null if the table does not exist
    /// or the current user cannot read it.
    /// </summary>
    Task<IReadOnlyList<ColumnInfo>?> DescribeTableAsync(
        string? schema, string table, CancellationToken cancellationToken);

    /// <summary>
    /// Runs a single read-only query within the configured time and row limits.
    /// Throws <see cref="QueryException"/> with a client-safe message if the query is rejected or fails.
    /// </summary>
    Task<QueryResult> RunQueryAsync(string sql, CancellationToken cancellationToken);
}