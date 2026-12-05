export const todayIso = (): string => new Date().toISOString().slice(0, 10);

/** "2026-12-31" to a readable local date. */
export function fmtDate(d: string | null | undefined): string {
  if (!d) return "–";
  const [y, m, day] = d.split("-").map(Number);
  return new Date(y, m - 1, day).toLocaleDateString(undefined, { day: "numeric", month: "short", year: "numeric" });
}

/** "09:30:00" to "09:30". */
export const fmtTime = (t: string | null | undefined): string => (t ? t.slice(0, 5) : "–");

/** <input type="time"> gives "HH:mm"; the API wants "HH:mm:ss". */
export const toApiTime = (t: string): string => (t.length === 5 ? `${t}:00` : t);

export type Phase = "upcoming" | "running" | "finished";
export function phaseOf(start: string, end: string): Phase {
  const t = todayIso();
  if (t < start) return "upcoming";
  if (t > end) return "finished";
  return "running";
}
