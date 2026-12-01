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

/// <summary>
/// Read-only access to a database. One implementation per database engine.
/// </summary>
public interface IDatabaseProvider
{
    Task<IReadOnlyList<TableInfo>> ListTablesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Returns the columns of a table, or null if the table does not exist
    /// or the current user cannot read it.
    /// </summary>
    Task<IReadOnlyList<ColumnInfo>?> DescribeTableAsync(
        string? schema, string table, CancellationToken cancellationToken);
}