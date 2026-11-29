import { useEffect, useState } from "react";
import * as api from "./api";
import type { ProcessResult } from "./api";

const SAMPLE = `date,category,customer,amount
2026-11-01,Electronics,Globex,1200.00
2026-11-01,Office,Initech,340.50
2026-11-02,Electronics,Umbrella,980.00
2026-11-02,Furniture,Hooli,1500.00
2026-11-03,Office,Globex,75.25
2026-11-03,Electronics,Initech,420.00
2026-11-04,Furniture,Umbrella,650.00
2026-11-04,Office,Hooli,bad-amount
2026-11-05,Electronics,Globex`;

function money(n: number): string {
  return n.toLocaleString("en-US", { minimumFractionDigits: 2, maximumFractionDigits: 2 });
}

export function App() {
  const [csv, setCsv] = useState(SAMPLE);
  const [result, setResult] = useState<ProcessResult | null>(null);
  const [loading, setLoading] = useState(false);
  const [error, setError] = useState("");
  const [online, setOnline] = useState<boolean | null>(null);

  useEffect(() => {
    api.health().then(() => setOnline(true)).catch(() => setOnline(false));
  }, []);

  async function run() {
    setLoading(true);
    setError("");
    setResult(null);
    try {
      setResult(await api.process(csv));
    } catch (e) {
      setError(e instanceof Error ? e.message : "Unknown error");
    } finally {
      setLoading(false);
    }
  }

  return (
    <div style={s.page}>
      <div style={s.card}>
        <div style={s.header}>
          <h1 style={s.h1}>Process Automation Mini</h1>
          {online !== null && (
            <span style={{ ...s.badge, background: online ? "#16a34a" : "#dc2626" }}>
              {online ? "API online" : "API offline"}
            </span>
          )}
        </div>
        <p style={s.muted}>
          Paste the order CSV (<code>date, category, customer, amount</code>) and get the summary
          report in a second: totals per category, grand total, averages, and every bad row flagged.
          The work people do by hand in Excel, done instantly.
        </p>

        <label style={s.label}>CSV data</label>
        <textarea
          style={s.textarea}
          value={csv}
          onChange={(e) => setCsv(e.target.value)}
          rows={11}
          spellCheck={false}
        />

        <button style={s.button} onClick={run} disabled={loading}>
          {loading ? "Processing…" : "Process"}
        </button>

        {error && <p style={s.error}>{error}</p>}

        {result && (
          <div style={s.results}>
            <div style={s.cards}>
              <Stat label="Valid rows" value={String(result.summary.rowCount)} />
              <Stat label="Grand total" value={money(result.summary.grandTotal)} />
              <Stat label="Average" value={money(result.summary.average)} />
              <Stat label="Min / Max" value={`${money(result.summary.min)} / ${money(result.summary.max)}`} />
              <Stat
                label="Errors"
                value={String(result.summary.errorCount)}
                danger={result.summary.errorCount > 0}
              />
            </div>

            <h2 style={s.h2}>By category</h2>
            <table style={s.table}>
              <thead>
                <tr>
                  <th style={s.th}>Category</th>
                  <th style={{ ...s.th, textAlign: "right" }}>Count</th>
                  <th style={{ ...s.th, textAlign: "right" }}>Total</th>
                </tr>
              </thead>
              <tbody>
                {result.byCategory.map((c) => (
                  <tr key={c.category}>
                    <td style={s.td}>{c.category}</td>
                    <td style={{ ...s.td, textAlign: "right" }}>{c.count}</td>
                    <td style={{ ...s.td, textAlign: "right" }}>{money(c.total)}</td>
                  </tr>
                ))}
              </tbody>
            </table>

            {result.errors.length > 0 && (
              <>
                <h2 style={s.h2}>Rejected rows ({result.errors.length})</h2>
                <ul style={s.errorList}>
                  {result.errors.map((e, i) => (
                    <li key={i} style={s.errorItem}>
                      <span style={s.errorLine}>line {e.line}</span>
                      <span style={s.errorMsg}>{e.message}</span>
                      <code style={s.errorRaw}>{e.raw}</code>
                    </li>
                  ))}
                </ul>
              </>
            )}
          </div>
        )}
      </div>
    </div>
  );
}

function Stat({ label, value, danger }: { label: string; value: string; danger?: boolean }) {
  return (
    <div style={s.stat}>
      <div style={s.statLabel}>{label}</div>
      <div style={{ ...s.statValue, color: danger ? "#dc2626" : "#0f172a" }}>{value}</div>
    </div>
  );
}

const s: Record<string, React.CSSProperties> = {
  page: { minHeight: "100vh", display: "grid", placeItems: "start center", background: "#0f172a", padding: "32px 16px", fontFamily: "system-ui, sans-serif" },
  card: { background: "#fff", padding: 28, borderRadius: 14, width: "100%", maxWidth: 720, boxShadow: "0 10px 40px rgba(0,0,0,.3)" },
  header: { display: "flex", alignItems: "center", justifyContent: "space-between", gap: 10, flexWrap: "wrap" },
  h1: { fontSize: 20, margin: 0 },
  h2: { fontSize: 15, margin: "22px 0 8px", color: "#334155" },
  badge: { color: "#fff", fontSize: 11, padding: "3px 9px", borderRadius: 20 },
  muted: { color: "#64748b", fontSize: 13, margin: "8px 0 16px", lineHeight: 1.5 },
  label: { display: "block", fontSize: 12, color: "#475569", margin: "12px 0 4px", fontWeight: 600 },
  textarea: { width: "100%", boxSizing: "border-box", padding: 10, border: "1px solid #cbd5e1", borderRadius: 8, fontSize: 13, fontFamily: "ui-monospace, monospace", resize: "vertical" },
  button: { marginTop: 16, padding: "10px 18px", background: "#2563eb", color: "#fff", border: 0, borderRadius: 8, cursor: "pointer", fontSize: 14, fontWeight: 600 },
  error: { color: "#dc2626", fontSize: 13, marginTop: 12 },
  results: { marginTop: 20 },
  cards: { display: "grid", gap: 10, gridTemplateColumns: "repeat(auto-fit, minmax(130px, 1fr))" },
  stat: { background: "#f8fafc", border: "1px solid #e2e8f0", borderRadius: 10, padding: "12px 14px" },
  statLabel: { fontSize: 11, color: "#64748b", textTransform: "uppercase", letterSpacing: 0.4 },
  statValue: { fontSize: 20, fontWeight: 700, marginTop: 4 },
  table: { width: "100%", borderCollapse: "collapse", fontSize: 14 },
  th: { textAlign: "left", padding: "8px 12px", color: "#475569", fontSize: 12, borderBottom: "1px solid #e2e8f0" },
  td: { padding: "8px 12px", borderBottom: "1px solid #f1f5f9" },
  errorList: { listStyle: "none", padding: 0, margin: 0, display: "grid", gap: 6 },
  errorItem: { display: "flex", alignItems: "center", gap: 10, flexWrap: "wrap", background: "#fef2f2", border: "1px solid #fecaca", borderRadius: 8, padding: "8px 12px", fontSize: 13 },
  errorLine: { fontWeight: 700, color: "#b91c1c", fontSize: 12 },
  errorMsg: { color: "#991b1b" },
  errorRaw: { color: "#64748b", fontFamily: "ui-monospace, monospace", fontSize: 12, marginLeft: "auto" },
};
