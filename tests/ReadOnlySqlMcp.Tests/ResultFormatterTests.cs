using System.Globalization;
using ReadOnlySqlMcp.Providers;
using ReadOnlySqlMcp.Services;

namespace ReadOnlySqlMcp.Tests;

public sealed class ResultFormatterTests
{
    [Theory]
    [InlineData("ru-RU")]
    [InlineData("en-US")]
    [InlineData("de-DE")]
    public void FormatValue_AnyCurrentCulture_UsesInvariantFormat(string culture)
    {
        var original = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo(culture);
        try
        {
            Assert.Equal("1234.5", ResultFormatter.FormatValue(1234.5m));
            Assert.Equal("2026-12-01", ResultFormatter.FormatValue(new DateOnly(2026, 12, 1)));
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    [Fact]
    public void FormatValue_Null_ReturnsSqlNull() =>
        Assert.Equal("NULL", ResultFormatter.FormatValue(null));

    [Fact]
    public void FormatValue_Boolean_ReturnsLowercase() =>
        Assert.Equal("true", ResultFormatter.FormatValue(true));

    [Fact]
    public void FormatValue_UtcDateTime_AddsUtcSuffix() =>
        Assert.Equal(
            "2026-01-03 10:00:00 UTC",
            ResultFormatter.FormatValue(new DateTime(2026, 1, 3, 10, 0, 0, DateTimeKind.Utc)));

    [Fact]
    public void FormatValue_DateTimeOffset_IncludesOffset() =>
        Assert.Equal(
            "2026-01-03 10:00:00 +00:00",
            ResultFormatter.FormatValue(new DateTimeOffset(2026, 1, 3, 10, 0, 0, TimeSpan.Zero)));

    [Fact]
    public void FormatValue_Bytes_ReturnsLengthOnly() =>
        Assert.Equal("<3 bytes>", ResultFormatter.FormatValue(new byte[] { 1, 2, 3 }));

    [Fact]
    public void FormatValue_PipeAndNewLine_StayInsideOneCell() =>
        Assert.Equal("a\\|b c", ResultFormatter.FormatValue("a|b\nc"));

    [Fact]
    public void FormatValue_LongText_IsCutWithEllipsis()
    {
        var result = ResultFormatter.FormatValue(new string('x', 300));

        Assert.Equal(ResultFormatter.MaxValueLength + 1, result.Length);
        Assert.EndsWith("…", result);
    }

    [Fact]
    public void Format_NoColumns_ReportsNoResultSet()
    {
        var result = new QueryResult([], [], Truncated: false);

        Assert.Equal("The statement completed and returned no result set.", ResultFormatter.Format(result));
    }

    [Fact]
    public void Format_NoRows_ListsColumns()
    {
        var result = new QueryResult(["id", "name"], [], Truncated: false);

        Assert.Equal("No rows. Columns: id, name.", ResultFormatter.Format(result));
    }

    [Fact]
    public void Format_Rows_BuildsMarkdownTableWithRowCount()
    {
        var result = new QueryResult(["id", "name"], [new object?[] { 1, "Emma" }], Truncated: false);

        var text = ResultFormatter.Format(result);

        Assert.Contains("| id | name |", text);
        Assert.Contains("| 1 | Emma |", text);
        Assert.EndsWith("1 row(s).", text);
    }

    [Fact]
    public void Format_Truncated_AddsNoteAboutMoreRows()
    {
        var result = new QueryResult(["id"], [new object?[] { 1 }], Truncated: true);

        Assert.Contains("Showing the first 1 rows; the query returned more.", ResultFormatter.Format(result));
    }

    [Fact]
    public void Format_UnnamedColumn_GetsGeneratedName()
    {
        var result = new QueryResult([""], [new object?[] { 42 }], Truncated: false);

        Assert.Contains("| column1 |", ResultFormatter.Format(result));
    }
}