using AutoFlow.Api.Processing;
using Xunit;

namespace AutoFlow.Tests;

public class CsvParserTests
{
    private readonly CsvParser _parser = new();

    private const string GoodCsv = """
        date,category,customer,amount
        2026-11-01,Electronics,Globex,1200.00
        2026-11-01,Office,Initech,340.50
        2026-11-02,Electronics,Umbrella,980.00
        """;

    [Fact]
    public void Parses_good_csv_and_skips_header()
    {
        var result = _parser.Parse(GoodCsv);

        Assert.Empty(result.Errors);
        Assert.Equal(3, result.Records.Count);

        var first = result.Records[0];
        Assert.Equal(new DateTime(2026, 11, 1), first.Date);
        Assert.Equal("Electronics", first.Category);
        Assert.Equal("Globex", first.Customer);
        Assert.Equal(1200.00m, first.Amount);
    }

    [Fact]
    public void Bad_rows_go_to_errors_and_the_rest_are_still_processed()
    {
        var csv = """
            date,category,customer,amount
            2026-11-01,Electronics,Globex,1200.00
            2026-11-02,Office,Initech,not-a-number
            2026-11-03,Furniture,Umbrella
            2026-11-04,Electronics,Hooli,650.00
            """;

        var result = _parser.Parse(csv);

        // Two good rows survive, two bad rows are reported.
        Assert.Equal(2, result.Records.Count);
        Assert.Equal(2, result.Errors.Count);

        var amountError = result.Errors[0];
        Assert.Equal(3, amountError.Line); // 1-based, including the header line
        Assert.Contains("invalid amount", amountError.Message);

        var columnError = result.Errors[1];
        Assert.Equal(4, columnError.Line);
        Assert.Contains("columns", columnError.Message);
    }

    [Fact]
    public void Empty_or_whitespace_input_is_safe()
    {
        foreach (var input in new[] { "", "   ", "\n\n", null })
        {
            var result = _parser.Parse(input);
            Assert.Empty(result.Records);
            Assert.Empty(result.Errors);
        }
    }

    [Fact]
    public void Amount_is_parsed_with_invariant_culture()
    {
        // The decimal point must stay a decimal point even on a tr-TR host, where the
        // current culture would otherwise read "1.50" as 150. No header -> positional columns.
        var result = _parser.Parse("2026-11-01,Office,Initech,1.50");

        var record = Assert.Single(result.Records);
        Assert.Equal(1.50m, record.Amount);
    }

    [Fact]
    public void Blank_lines_between_rows_are_ignored()
    {
        var csv = "date,category,customer,amount\n\n2026-11-01,Office,Initech,10.00\n\n";

        var result = _parser.Parse(csv);

        Assert.Single(result.Records);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void Empty_category_is_rejected()
    {
        var result = _parser.Parse("2026-11-01,,Initech,10.00");

        var error = Assert.Single(result.Errors);
        Assert.Contains("category is required", error.Message);
    }
}
