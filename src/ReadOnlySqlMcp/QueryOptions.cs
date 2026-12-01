namespace ReadOnlySqlMcp;

/// <summary>
/// Safety limits for run_query. Bound from the "Mcp" configuration section.
/// </summary>
public sealed class QueryOptions
{
    public const string SectionName = "Mcp";

    /// <summary>
	/// Queries running longer than this are cancelled by the database.
	/// </summary>
    public int QueryTimeoutSeconds { get; set; } = 5;

    /// <summary>
	/// At most this many rows are returned to the client.
	/// </summary>
    public int MaxRows { get; set; } = 100;

    /// <summary>
	/// Longer query texts are rejected before reaching the database.
	/// </summary>
    public int MaxQueryLength { get; set; } = 10_000;
}