using Microsoft.SqlServer.TransactSql.ScriptDom;
using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace ReadOnlySqlMcp.Providers;

public sealed class SqlServerProvider(
	string connectionString,
	IOptions<QueryOptions> options,
	ILogger<SqlServerProvider> logger) : IDatabaseProvider
{
	public string EngineName => "SQL Server";

	public async Task<IReadOnlyList<TableInfo>> ListTablesAsync(CancellationToken cancellationToken)
	{
		const string sql = """
            SELECT TABLE_SCHEMA, TABLE_NAME, TABLE_TYPE
            FROM INFORMATION_SCHEMA.TABLES
            ORDER BY TABLE_SCHEMA, TABLE_NAME
            """;

		await using var connection = new SqlConnection(connectionString);
		await connection.OpenAsync(cancellationToken);
		await using var command = new SqlCommand(sql, connection);
		await using var reader = await command.ExecuteReaderAsync(cancellationToken);

		var tables = new List<TableInfo>();
		while (await reader.ReadAsync(cancellationToken))
		{
			tables.Add(new TableInfo(reader.GetString(0), reader.GetString(1), reader.GetString(2)));
		}

		return tables;
	}

	public async Task<IReadOnlyList<ColumnInfo>?> DescribeTableAsync(
		string? schema, string table, CancellationToken cancellationToken)
	{
		const string sql = """
            DECLARE @name nvarchar(600) = QUOTENAME(ISNULL(@schema, SCHEMA_NAME())) + N'.' + QUOTENAME(@table);

            SELECT c.name,
                   TYPE_NAME(c.user_type_id) +
                   CASE
                       WHEN TYPE_NAME(c.user_type_id) IN ('nvarchar', 'nchar')
                           THEN '(' + IIF(c.max_length = -1, 'max', CAST(c.max_length / 2 AS varchar(10))) + ')'
                       WHEN TYPE_NAME(c.user_type_id) IN ('varchar', 'char', 'varbinary', 'binary')
                           THEN '(' + IIF(c.max_length = -1, 'max', CAST(c.max_length AS varchar(10))) + ')'
                       WHEN TYPE_NAME(c.user_type_id) IN ('decimal', 'numeric')
                           THEN '(' + CAST(c.precision AS varchar(10)) + ',' + CAST(c.scale AS varchar(10)) + ')'
                       ELSE ''
                   END,
                   c.is_nullable,
                   dc.definition,
                   CAST(CASE WHEN EXISTS (
                       SELECT 1
                       FROM sys.indexes i
                       JOIN sys.index_columns ic ON ic.object_id = i.object_id AND ic.index_id = i.index_id
                       WHERE i.object_id = c.object_id AND i.is_primary_key = 1 AND ic.column_id = c.column_id
                   ) THEN 1 ELSE 0 END AS bit),
                   (
                       SELECT TOP (1)
                              OBJECT_SCHEMA_NAME(fkc.referenced_object_id) + '.' +
                              OBJECT_NAME(fkc.referenced_object_id) + '(' +
                              COL_NAME(fkc.referenced_object_id, fkc.referenced_column_id) + ')'
                       FROM sys.foreign_key_columns fkc
                       WHERE fkc.parent_object_id = c.object_id
                         AND fkc.parent_column_id = c.column_id
                         AND (SELECT COUNT(*) FROM sys.foreign_key_columns x
                              WHERE x.constraint_object_id = fkc.constraint_object_id) = 1
                   )
            FROM sys.columns c
            LEFT JOIN sys.default_constraints dc ON dc.object_id = c.default_object_id
            WHERE c.object_id = OBJECT_ID(@name)
              AND HAS_PERMS_BY_NAME(@name, 'OBJECT', 'SELECT') = 1
            ORDER BY c.column_id;
            """;

		await using var connection = new SqlConnection(connectionString);
		await connection.OpenAsync(cancellationToken);
		await using var command = new SqlCommand(sql, connection);
		command.Parameters.Add(new SqlParameter("@schema", System.Data.SqlDbType.NVarChar, 128)
		{
			Value = (object?)schema ?? DBNull.Value
		});
		command.Parameters.Add(new SqlParameter("@table", System.Data.SqlDbType.NVarChar, 128) { Value = table });

		await using var reader = await command.ExecuteReaderAsync(cancellationToken);

		var columns = new List<ColumnInfo>();
		while (await reader.ReadAsync(cancellationToken))
		{
			columns.Add(new ColumnInfo(
				Name: reader.GetString(0),
				DataType: reader.GetString(1),
				IsNullable: reader.GetBoolean(2),
				DefaultValue: reader.IsDBNull(3) ? null : reader.GetString(3),
				IsPrimaryKey: reader.GetBoolean(4),
				References: reader.IsDBNull(5) ? null : reader.GetString(5)));
		}

		return columns.Count == 0 ? null : columns;
	}

	public async Task<QueryResult> RunQueryAsync(string sql, CancellationToken cancellationToken)
	{
		var limits = options.Value;

		if (string.IsNullOrWhiteSpace(sql))
		{
			throw new QueryException("Query text is empty.");
		}

		if (sql.Length > limits.MaxQueryLength)
		{
			throw new QueryException(
				$"Query is too long: {sql.Length} characters, the limit is {limits.MaxQueryLength}.");
		}

		EnsureSingleSelect(sql);

		await using var connection = new SqlConnection(connectionString);
		await connection.OpenAsync(cancellationToken);

		await using var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);

		try
		{
			await using var command = new SqlCommand(sql, connection, transaction)
			{
				CommandTimeout = limits.QueryTimeoutSeconds
			};

			await using var reader = await command.ExecuteReaderAsync(cancellationToken);

			var columns = Enumerable.Range(0, reader.FieldCount).Select(reader.GetName).ToList();
			var rows = new List<object?[]>();
			var truncated = false;

			while (await reader.ReadAsync(cancellationToken))
			{
				if (rows.Count == limits.MaxRows)
				{
					truncated = true;
					break;
				}

				var values = new object?[reader.FieldCount];
				for (var i = 0; i < values.Length; i++)
				{
					values[i] = await reader.IsDBNullAsync(i, cancellationToken) ? null : reader.GetValue(i);
				}

				rows.Add(values);
			}

			return new QueryResult(columns, rows, truncated);
		}
		catch (SqlException ex)
		{
			logger.LogWarning(ex, "Query rejected by SQL Server ({Number})", ex.Number);
			throw new QueryException(ToClientMessage(ex, limits), ex);
		}
	}

	/// <summary>
	/// Parses the text with the official T-SQL parser and allows exactly one SELECT without INTO.
	/// Public and static so it can be unit-tested without a database.
	/// </summary>
	public static void EnsureSingleSelect(string sql)
	{
		var parser = new TSql160Parser(initialQuotedIdentifiers: true);
		var fragment = parser.Parse(new StringReader(sql), out IList<ParseError> errors);

		if (errors.Count > 0)
		{
			var error = errors[0];
			throw new QueryException(
				$"SQL syntax error at line {error.Line}, column {error.Column}: {error.Message}");
		}

		var statements = ((TSqlScript)fragment).Batches.SelectMany(b => b.Statements).ToList();

		if (statements.Count != 1)
		{
			throw new QueryException("Only one SQL statement per call is allowed.");
		}

		if (statements[0] is not SelectStatement select)
		{
			throw new QueryException("Only read-only queries are allowed. This server cannot change data.");
		}

		if (select.Into is not null)
		{
			throw new QueryException("SELECT ... INTO creates a table and is not allowed. Use a plain SELECT.");
		}
	}

	/// <summary>
	/// Turns a SQL Server error into a short message the client can act on.
	/// </summary>
	private static string ToClientMessage(SqlException ex, QueryOptions limits)
	{
		var message = ex.Errors.Count > 0 ? ex.Errors[0].Message : ex.Message;

		return ex.Number switch
		{
			-2 => $"Query timed out after {limits.QueryTimeoutSeconds} s. Add filters or aggregate the data.",
			229 => $"Permission denied: {message}",
			_ => $"SQL error: {message}"
		};
	}
}