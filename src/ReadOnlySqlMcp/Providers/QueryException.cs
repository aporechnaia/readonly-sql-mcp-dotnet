namespace ReadOnlySqlMcp.Providers;

/// <summary>
/// An expected query failure (rejected write, timeout, SQL error).
/// The message is safe to show to the client.
/// </summary>
public sealed class QueryException(string message, Exception? innerException = null)
	: Exception(message, innerException);