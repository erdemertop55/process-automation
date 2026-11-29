using System.Globalization;
using AutoFlow.Api.Domain;

namespace AutoFlow.Api.Processing;

/// <summary>
/// Turns pasted/uploaded CSV text into typed <see cref="OrderRecord"/>s. Bad rows (missing
/// columns, non-numeric amount, unparseable date, empty category) are collected into an error
/// list instead of throwing, so one broken line never stops the rest of the file.
///
/// All number/date parsing goes through <see cref="CultureInfo.InvariantCulture"/> on purpose:
/// on a Turkish-culture host "1.50" would otherwise parse as 150 (dot read as a thousands
/// separator) and ISO dates would be misread. Pure logic, no I/O — easy to unit test.
/// </summary>
public class CsvParser
{
    // Columns the report understands. A header row, if present, is matched against these names;
    // without a header the parser assumes this exact left-to-right order.
    private static readonly string[] CanonicalColumns = { "date", "category", "customer", "amount" };

    public ParseResult Parse(string? csv)
    {
        var result = new ParseResult();
        if (string.IsNullOrWhiteSpace(csv))
            return result;

        // Normalise line endings so Windows (\r\n), Unix (\n) and old Mac (\r) inputs all work.
        var lines = csv.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

        // Default positional mapping: date, category, customer, amount.
        int[] map = { 0, 1, 2, 3 };
        var headerChecked = false;

        for (var i = 0; i < lines.Length; i++)
        {
            var lineNo = i + 1; // 1-based so error messages point at the real line in the input
            var raw = lines[i];
            if (string.IsNullOrWhiteSpace(raw))
                continue;

            var cells = raw.Split(',');

            // The first non-empty line may be a header; if so, use it to map columns and skip it.
            if (!headerChecked)
            {
                headerChecked = true;
                if (LooksLikeHeader(cells))
                {
                    map = BuildColumnMap(cells);
                    continue;
                }
            }

            var record = ParseRow(lineNo, raw, cells, map, out var error);
            if (error is not null)
                result.Errors.Add(error);
            else
                result.Records.Add(record!);
        }

        return result;
    }

    private static OrderRecord? ParseRow(int lineNo, string raw, string[] cells, int[] map, out RowError? error)
    {
        var needed = 0;
        foreach (var m in map)
            needed = Math.Max(needed, m + 1);

        if (cells.Length < needed)
        {
            error = new RowError(lineNo, raw.Trim(), $"expected at least {needed} columns, got {cells.Length}");
            return null;
        }

        var dateCell = cells[map[0]].Trim();
        var category = cells[map[1]].Trim();
        var customer = cells[map[2]].Trim();
        var amountCell = cells[map[3]].Trim();

        var problems = new List<string>();

        if (!DateTime.TryParse(dateCell, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
            problems.Add($"invalid date '{dateCell}'");

        if (category.Length == 0)
            problems.Add("category is required");

        if (!decimal.TryParse(amountCell, NumberStyles.Number, CultureInfo.InvariantCulture, out var amount))
            problems.Add($"invalid amount '{amountCell}'");

        if (problems.Count > 0)
        {
            error = new RowError(lineNo, raw.Trim(), string.Join("; ", problems));
            return null;
        }

        error = null;
        return new OrderRecord(lineNo, date, category, customer, amount);
    }

    /// <summary>A line is treated as a header when any cell is exactly one of the known column names.</summary>
    private static bool LooksLikeHeader(string[] cells)
    {
        foreach (var cell in cells)
        {
            var c = cell.Trim();
            foreach (var name in CanonicalColumns)
            {
                // Ordinal (not culture) comparison: immune to the Turkish dotless-i problem.
                if (string.Equals(c, name, StringComparison.OrdinalIgnoreCase))
                    return true;
            }
        }
        return false;
    }

    /// <summary>Maps each canonical column to its index in the header; falls back to positional when absent.</summary>
    private static int[] BuildColumnMap(string[] header)
    {
        var map = new int[CanonicalColumns.Length];
        for (var c = 0; c < CanonicalColumns.Length; c++)
        {
            var idx = -1;
            for (var h = 0; h < header.Length; h++)
            {
                if (string.Equals(header[h].Trim(), CanonicalColumns[c], StringComparison.OrdinalIgnoreCase))
                {
                    idx = h;
                    break;
                }
            }
            map[c] = idx >= 0 ? idx : c;
        }
        return map;
    }
}
