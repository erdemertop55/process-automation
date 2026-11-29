export interface CategorySummary {
  category: string;
  count: number;
  total: number;
}

export interface Summary {
  rowCount: number;
  grandTotal: number;
  min: number;
  max: number;
  average: number;
  errorCount: number;
}

export interface RowError {
  line: number;
  raw: string;
  message: string;
}

export interface ProcessResult {
  summary: Summary;
  byCategory: CategorySummary[];
  errors: RowError[];
}

export async function process(csv: string): Promise<ProcessResult> {
  const res = await fetch("/api/process", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ csv }),
  });
  if (!res.ok) {
    const msg = await res.text().catch(() => "");
    throw new Error(`Processing failed (${res.status}) ${msg}`);
  }
  return res.json();
}

export async function health(): Promise<{ status: string }> {
  const res = await fetch("/health");
  return res.json();
}
