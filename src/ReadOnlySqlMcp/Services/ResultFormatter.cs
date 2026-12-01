using System.Globalization;
using System.Text;
using ReadOnlySqlMcp.Providers;

namespace ReadOnlySqlMcp.Services;

/// <summary>
/// Formats query results as a Markdown table for the client.
/// </summary>
public static class ResultFormatter
{
	/// <summary>
	/// Longer values are cut to keep responses small.
	/// </summary>
	public const int MaxValueLength = 200;

	public static string Format(QueryResult result)
	{
		if (result.Columns.Count == 0)
		{
			return "The statement completed and returned no result set.";
		}

		if (result.Rows.Count == 0)
		{
			return $"No rows. Columns: {string.Join(", ", result.Columns)}.";
		}

		var text = new StringBuilder();

		var headers = result.Columns.Select((name, i) => string.IsNullOrEmpty(name) ? $"column{i + 1}" : name);
		text.AppendLine("| " + string.Join(" | ", headers.Select(Escape)) + " |");
		text.AppendLine("|" + string.Concat(Enumerable.Repeat(" --- |", result.Columns.Count)));

		foreach (var row in result.Rows)
		{
			text.AppendLine("| " + string.Join(" | ", row.Select(FormatValue)) + " |");
		}

		text.AppendLine();
		text.Append(result.Truncated
			? $"Showing the first {result.Rows.Count} rows; the query returned more. " +
			  "Add WHERE or LIMIT, or aggregate with COUNT/SUM, to see the rest."
			: $"{result.Rows.Count} row(s).");

		return text.ToString();
	}

	/// <summary>
	/// Formats one value the same way on any machine, regardless of regional settings.
	/// </summary>
	public static string FormatValue(object? value)
	{
		var text = value switch
		{
			null => "NULL",
			bool b => b ? "true" : "false",
			byte[] bytes => $"<{bytes.Length} bytes>",
			DateTime dt when dt.Kind == DateTimeKind.Utc =>
				dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + " UTC",
			DateTime dt => dt.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture),
			DateOnly d => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
			DateTimeOffset dto => dto.ToString("yyyy-MM-dd HH:mm:ss zzz", CultureInfo.InvariantCulture),
			IFormattable f => f.ToString(null, CultureInfo.InvariantCulture),
			_ => value.ToString() ?? ""
		};

		if (text.Length > MaxValueLength)
		{
			text = text[..MaxValueLength] + "…";
		}

		return Escape(text);
	}

	/// <summary>
	/// Keeps a value inside one table cell.
	/// </summary>
	private static string Escape(string text) =>
		text.Replace("|", "\\|").Replace("\r", " ").Replace("\n", " ");
}