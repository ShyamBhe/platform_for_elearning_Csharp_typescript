import { phaseOf } from "../utils";

const PHASE_LABEL = { upcoming: "Upcoming", running: "Running", finished: "Finished" } as const;
const PHASE_CLASS = { upcoming: "pill warn", running: "pill ok", finished: "pill" } as const;

/*
This calls the phaseOf() function from utils/dates.ts.

It determines whether the course is:
- upcoming
- running
- finished
We would need to inspect phaseOf() in utils/dates.ts to understand its exact date calculation and boundary conditions.

*/
export function PhasePill({ start, end }: { start: string; end: string }) {
  const phase = phaseOf(start, end);
  return <span className={PHASE_CLASS[phase]}>{PHASE_LABEL[phase]}</span>;
}
