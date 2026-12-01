using Npgsql;

namespace ReadOnlySqlMcp.Providers;

public sealed class PostgresProvider(NpgsqlDataSource dataSource) : IDatabaseProvider
{
    public async Task<IReadOnlyList<TableInfo>> ListTablesAsync(CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT table_schema, table_name, table_type
            FROM information_schema.tables
            WHERE table_schema NOT IN ('pg_catalog', 'information_schema')
            ORDER BY table_schema, table_name
            """;

        await using var command = dataSource.CreateCommand(sql);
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
        // pg_catalog is used instead of information_schema: information_schema hides
        // constraints (primary/foreign keys) from users that only have SELECT.
        const string sql = """
            WITH t AS (
                SELECT to_regclass(format('%I.%I', COALESCE($1::text, current_schema()), $2::text)) AS oid
            )
            SELECT a.attname,
                   format_type(a.atttypid, a.atttypmod),
                   NOT a.attnotnull,
                   pg_get_expr(d.adbin, d.adrelid),
                   EXISTS (
                       SELECT 1 FROM pg_index i
                       WHERE i.indrelid = a.attrelid
                         AND i.indisprimary
                         AND a.attnum = ANY (i.indkey)
                   ),
                   (
                       SELECT format('%s(%I)', con.confrelid::regclass, ra.attname)
                       FROM pg_constraint con
                       JOIN pg_attribute ra ON ra.attrelid = con.confrelid AND ra.attnum = con.confkey[1]
                       WHERE con.contype = 'f'
                         AND con.conrelid = a.attrelid
                         AND con.conkey = ARRAY[a.attnum]
                       LIMIT 1
                   )
            FROM t
            JOIN pg_attribute a ON a.attrelid = t.oid
            LEFT JOIN pg_attrdef d ON d.adrelid = a.attrelid AND d.adnum = a.attnum
            WHERE a.attnum > 0
              AND NOT a.attisdropped
              AND has_table_privilege(t.oid, 'SELECT')
            ORDER BY a.attnum
            """;

        await using var command = dataSource.CreateCommand(sql);
        command.Parameters.Add(new NpgsqlParameter { Value = (object?)schema ?? DBNull.Value });
        command.Parameters.Add(new NpgsqlParameter { Value = table });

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
}