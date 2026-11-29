namespace AutoFlow.Api.Domain;

/// <summary>Incoming request: raw CSV text pasted or uploaded by the user.</summary>
public record ProcessRequest
{
    /// <summary>CSV text. Expected columns: date, category, customer, amount.</summary>
    public string Csv { get; init; } = "";
}

/// <summary>One valid, typed order row. <see cref="Line"/> is the 1-based line in the input.</summary>
public record OrderRecord(int Line, DateTime Date, string Category, string Customer, decimal Amount);

/// <summary>A row that could not be parsed, kept so the report can show exactly what failed and where.</summary>
public record RowError(int Line, string Raw, string Message);

/// <summary>Output of the parser: the rows that were valid and the ones that were not.</summary>
public record ParseResult
{
    public List<OrderRecord> Records { get; init; } = new();
    public List<RowError> Errors { get; init; } = new();
}

/// <summary>Per-category rollup: how many orders and how much they total.</summary>
public record CategorySummary(string Category, int Count, decimal Total);

/// <summary>Headline numbers for the whole batch.</summary>
public record Summary
{
    /// <summary>Number of valid rows that made it into the report.</summary>
    public int RowCount { get; init; }

    public decimal GrandTotal { get; init; }
    public decimal Min { get; init; }
    public decimal Max { get; init; }
    public decimal Average { get; init; }

    /// <summary>How many rows were rejected (see <see cref="ProcessResponse.Errors"/>).</summary>
    public int ErrorCount { get; init; }
}

/// <summary>The full report returned by POST /api/process.</summary>
public record ProcessResponse
{
    public Summary Summary { get; init; } = new();
    public List<CategorySummary> ByCategory { get; init; } = new();
    public List<RowError> Errors { get; init; } = new();
}
