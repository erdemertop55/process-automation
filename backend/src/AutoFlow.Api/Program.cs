using AutoFlow.Api.Domain;
using AutoFlow.Api.Processing;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddCors(o => o.AddDefaultPolicy(p =>
    p.AllowAnyHeader().AllowAnyMethod().AllowAnyOrigin()));

// The two pieces of real work are stateless and pure, so they are plain singletons.
builder.Services.AddSingleton<CsvParser>();
builder.Services.AddSingleton<ReportBuilder>();

var app = builder.Build();

app.MapOpenApi();
app.UseCors();

app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

// Paste/upload CSV -> parse + validate -> summary report. Bad rows come back in `errors`.
app.MapPost("/api/process", (ProcessRequest req, CsvParser parser, ReportBuilder reporter) =>
{
    var parsed = parser.Parse(req.Csv);
    var response = reporter.Build(parsed);
    return Results.Ok(response);
});

app.Run();

public partial class Program { }
