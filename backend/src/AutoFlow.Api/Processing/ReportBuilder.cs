using AutoFlow.Api.Domain;

namespace AutoFlow.Api.Processing;

/// <summary>
/// Aggregates parsed order rows into the summary a human would otherwise build by hand in Excel:
/// per-category count and total, grand total, min/max/average order value, and how many rows failed.
/// Pure logic, no I/O.
/// </summary>
public class ReportBuilder
{
    public ProcessResponse Build(ParseResult parsed)
    {
        var records = parsed.Records;

        var byCategory = records
            .GroupBy(r => r.Category, StringComparer.Ordinal)
            .Select(g => new CategorySummary(g.Key, g.Count(), g.Sum(r => r.Amount)))
            .OrderByDescending(c => c.Total)
            .ThenBy(c => c.Category, StringComparer.Ordinal)
            .ToList();

        var amounts = records.Select(r => r.Amount).ToList();
        var hasRows = amounts.Count > 0;

        var summary = new Summary
        {
            RowCount = records.Count,
            GrandTotal = amounts.Sum(),
            Min = hasRows ? amounts.Min() : 0m,
            Max = hasRows ? amounts.Max() : 0m,
            // decimal Average keeps money math exact (no binary-float drift); round for display.
            Average = hasRows ? Math.Round(amounts.Average(), 2, MidpointRounding.AwayFromZero) : 0m,
            ErrorCount = parsed.Errors.Count,
        };

        return new ProcessResponse
        {
            Summary = summary,
            ByCategory = byCategory,
            Errors = parsed.Errors,
        };
    }
}
