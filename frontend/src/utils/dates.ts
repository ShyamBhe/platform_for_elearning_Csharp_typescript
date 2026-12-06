export const todayIso = (): string => new Date().toISOString().slice(0, 10);

/** <input type="time"> gives "HH:mm"; the API wants "HH:mm:ss". */
export const toApiTime = (t: string): string => (t.length === 5 ? `${t}:00` : t);

export type Phase = "upcoming" | "running" | "finished";
export function phaseOf(start: string, end: string): Phase {
  const t = todayIso();
  if (t < start) return "upcoming";
  if (t > end) return "finished";
  return "running";
}
