using ReadOnlySqlMcp.Providers;

namespace ReadOnlySqlMcp.Tests;

public sealed class SqlServerQueryCheckTests
{
    [Theory]
    [InlineData("SELECT * FROM customers")]
    [InlineData("SELECT TOP 5 full_name FROM customers ORDER BY full_name;")]
    [InlineData("SELECT * FROM customers WHERE full_name LIKE 'test;test'")]
    [InlineData("-- harmless comment; DELETE FROM orders\nSELECT 1")]
    [InlineData("WITH t AS (SELECT 1 AS n) SELECT n FROM t")]
    public void EnsureSingleSelect_SingleSelect_IsAllowed(string sql)
    {
        var exception = Record.Exception(() => SqlServerProvider.EnsureSingleSelect(sql));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData("SELECT 1 DELETE FROM orders")]
    [InlineData("SELECT 1; DELETE FROM orders")]
    [InlineData("SELECT 1\nGO\nSELECT 2")]
    public void EnsureSingleSelect_SeveralStatements_IsRejected(string sql)
    {
        var exception = Assert.Throws<QueryException>(() => SqlServerProvider.EnsureSingleSelect(sql));

        Assert.Equal("Only one SQL statement per call is allowed.", exception.Message);
    }

    [Theory]
    [InlineData("DELETE FROM orders")]
    [InlineData("UPDATE customers SET country = 'X'")]
    [InlineData("DROP TABLE customers")]
    [InlineData("CREATE TABLE hack (id int)")]
    [InlineData("EXEC sp_who")]
    public void EnsureSingleSelect_NotASelect_IsRejected(string sql)
    {
        var exception = Assert.Throws<QueryException>(() => SqlServerProvider.EnsureSingleSelect(sql));

        Assert.Equal("Only read-only queries are allowed. This server cannot change data.", exception.Message);
    }

    [Fact]
    public void EnsureSingleSelect_SelectInto_IsRejected()
    {
        var exception = Assert.Throws<QueryException>(
            () => SqlServerProvider.EnsureSingleSelect("SELECT * INTO hack FROM customers"));

        Assert.StartsWith("SELECT ... INTO creates a table", exception.Message);
    }

    [Fact]
    public void EnsureSingleSelect_Typo_ReportsSyntaxErrorWithPosition()
    {
        var exception = Assert.Throws<QueryException>(
            () => SqlServerProvider.EnsureSingleSelect("SELEC * FROM customers"));

        Assert.StartsWith("SQL syntax error at line 1", exception.Message);
    }
}