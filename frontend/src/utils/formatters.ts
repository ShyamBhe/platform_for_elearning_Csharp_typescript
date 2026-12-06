/** "2026-12-31" to a readable local date. */
export function fmtDate(d: string | null | undefined): string {
  if (!d) return "–";
  const [y, m, day] = d.split("-").map(Number);
  return new Date(y, m - 1, day).toLocaleDateString(undefined, { day: "numeric", month: "short", year: "numeric" });
}

/** "09:30:00" to "09:30". */
export const fmtTime = (t: string | null | undefined): string => (t ? t.slice(0, 5) : "–");
