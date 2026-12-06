import { useCallback, useState } from "react";

/** The shape of the `run` function returned by useRun. Handy for passing it down to child components. */
export type RunFn = (fn: () => Promise<unknown>, ok?: string) => Promise<boolean>;

/** Runs a mutation, remembers its error or success message, and optionally reloads afterwards. */
export function useRun(reload?: () => void) {
  const [error, setError] = useState<string | null>(null);
  const [message, setMessage] = useState<string | null>(null);

  const run: RunFn = useCallback(
    async (fn, ok) => {
      setError(null);
      setMessage(null);
      try {
        await fn();
        if (ok) setMessage(ok);
        reload?.();
        return true;
      } catch (e) {
        setError((e as Error).message);
        return false;
      }
    },
    [reload],
  );

  return { run, error, message };
}
