using AutoFlow.Api.Domain;
using AutoFlow.Api.Processing;
using Xunit;

namespace AutoFlow.Tests;

public class ReportBuilderTests
{
    private readonly ReportBuilder _builder = new();

    private static OrderRecord Row(string category, decimal amount) =>
        new(1, new DateTime(2026, 11, 1), category, "Customer", amount);

    [Fact]
    public void Computes_category_rollups_and_grand_total()
    {
        var parsed = new ParseResult
        {
            Records =
            {
                Row("Electronics", 1200m),
                Row("Office", 300m),
                Row("Electronics", 800m),
                Row("Office", 200m),
            },
        };

        var report = _builder.Build(parsed);

        Assert.Equal(2500m, report.Summary.GrandTotal);
        Assert.Equal(4, report.Summary.RowCount);
        Assert.Equal(0, report.Summary.ErrorCount);

        // Sorted by total descending: Electronics (2000) before Office (500).
        Assert.Equal(2, report.ByCategory.Count);

        var electronics = report.ByCategory[0];
        Assert.Equal("Electronics", electronics.Category);
        Assert.Equal(2, electronics.Count);
        Assert.Equal(2000m, electronics.Total);

        var office = report.ByCategory[1];
        Assert.Equal("Office", office.Category);
        Assert.Equal(2, office.Count);
        Assert.Equal(500m, office.Total);
    }

    [Fact]
    public void Computes_min_max_and_average()
    {
        var parsed = new ParseResult
        {
            Records = { Row("A", 10m), Row("A", 20m), Row("A", 30m) },
        };

        var report = _builder.Build(parsed);

        Assert.Equal(10m, report.Summary.Min);
        Assert.Equal(30m, report.Summary.Max);
        Assert.Equal(20m, report.Summary.Average);
    }

    [Fact]
    public void Carries_the_error_count_through()
    {
        var parsed = new ParseResult
        {
            Records = { Row("A", 10m) },
            Errors = { new RowError(2, "bad", "invalid amount 'x'") },
        };

        var report = _builder.Build(parsed);

        Assert.Equal(1, report.Summary.ErrorCount);
        Assert.Single(report.Errors);
    }

    [Fact]
    public void Empty_input_produces_zeroed_report()
    {
        var report = _builder.Build(new ParseResult());

        Assert.Equal(0, report.Summary.RowCount);
        Assert.Equal(0m, report.Summary.GrandTotal);
        Assert.Equal(0m, report.Summary.Min);
        Assert.Equal(0m, report.Summary.Max);
        Assert.Equal(0m, report.Summary.Average);
        Assert.Empty(report.ByCategory);
        Assert.Empty(report.Errors);
    }
}
