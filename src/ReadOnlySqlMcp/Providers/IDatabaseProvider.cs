namespace ReadOnlySqlMcp.Providers;

/// <summary>
/// A table or view the server can read.
/// </summary>
public sealed record TableInfo(string Schema, string Name, string Type);

/// <summary>
/// Read-only access to a database. One implementation per database engine.
/// </summary>
public interface IDatabaseProvider
{
    Task<IReadOnlyList<TableInfo>> ListTablesAsync(CancellationToken cancellationToken);
}