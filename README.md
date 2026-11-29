# Process Automation Mini (.NET 10 + React)

![CI](https://github.com/erdemertop55/process-automation/actions/workflows/ci.yml/badge.svg)
![.NET](https://img.shields.io/badge/.NET-10-512BD4)
![React](https://img.shields.io/badge/React-18-61DAFB)
![License](https://img.shields.io/badge/license-MIT-green)

A small end-to-end example of automating a manual office task. You paste or upload an orders CSV
(`date, category, customer, amount`); the backend parses it, validates every row, and returns a
summary report: **totals and counts per category, grand total, min/max/average order value, and a
list of the exact rows that failed with why**. The kind of thing people spend an afternoon doing by
hand in Excel, returned in a second.

Backend is ASP.NET Core (minimal API); frontend is React + Vite + TypeScript. One `docker compose up`.

## Why this design

- **Pure logic in two testable classes.** `CsvParser` (text → typed rows + error list) and
  `ReportBuilder` (rows → aggregated report) have no I/O, so they are covered by fast, deterministic
  unit tests. The minimal API is a thin layer that wires them together.
- **Bad rows never stop the job.** A row with a missing column, a non-numeric amount, an unparseable
  date, or a blank category is pushed to an error list and the rest of the file keeps processing —
  exactly what you want when a human pastes real-world data.
- **Culture-safe parsing.** All number and date parsing uses `CultureInfo.InvariantCulture`, so
  `1.50` stays `1.50` and ISO dates are read correctly even on a machine whose culture is `tr-TR`
  (where the current culture would read `1.50` as `150`).

## Run it

### With Docker

```bash
docker compose up --build
```

- Web: http://localhost:5173
- API: http://localhost:8080 (`/health`)

Paste a CSV, press **Process**.

### Locally

```bash
cd backend/src/AutoFlow.Api && dotnet run
cd frontend && npm install && npm run dev
```

## API

`POST /api/process`

```json
{ "csv": "date,category,customer,amount\n2026-11-01,Electronics,Globex,1200.00" }
```

Response:

```json
{
  "summary": {
    "rowCount": 1,
    "grandTotal": 1200.00,
    "min": 1200.00,
    "max": 1200.00,
    "average": 1200.00,
    "errorCount": 0
  },
  "byCategory": [
    { "category": "Electronics", "count": 1, "total": 1200.00 }
  ],
  "errors": []
}
```

- A header row is detected and used to map columns; without one, the canonical order
  `date, category, customer, amount` is assumed.
- Rejected rows appear in `errors` as `{ line, raw, message }` (1-based line numbers, matching the
  input) and are counted in `summary.errorCount`.

`GET /health` → `{ "status": "ok" }`.

## Tests

```bash
cd backend && dotnet test
```

Covers: a clean CSV parses to typed rows (header skipped); bad rows (letter amount, missing column,
empty category) land in the error list while good rows still process; `1.50` parses under invariant
culture; empty/whitespace input is safe; and `ReportBuilder` computes category rollups, grand total,
min/max/average, and propagates the error count.

## Project layout

```
backend/src/AutoFlow.Api/
  Domain/Models.cs                request/response + record types
  Processing/CsvParser.cs         text → typed rows + error list (pure)
  Processing/ReportBuilder.cs     rows → aggregated report (pure)
  Program.cs                      minimal API (POST /api/process, GET /health)
backend/tests/AutoFlow.Tests/     CsvParser + ReportBuilder unit tests
frontend/src/                     React app (paste CSV → report)
.github/workflows/ci.yml          build + test (backend) and build (frontend)
docker-compose.yml                api + web
```

## Tech

.NET 10, ASP.NET Core minimal API, React 18, Vite, TypeScript, Docker, GitHub Actions.

## Notes / scope

- The CSV reader is a straightforward comma split; it does not handle quoted fields that contain
  commas. A real import step would use a full CSV library (e.g. CsvHelper) for that — the parsing and
  reporting logic stays the same.
- `decimal` is used throughout for money, so there is no binary-float rounding drift in the totals.

## License

MIT — see [LICENSE](LICENSE).
