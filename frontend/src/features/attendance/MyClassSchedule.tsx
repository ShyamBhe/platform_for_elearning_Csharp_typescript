import type { MyClass } from "../../types";
import { fmtDate, fmtTime, todayIso } from "../../utils";

/** A student's upcoming classes, plus a collapsible list of past classes with their attendance. */
export function MyClassSchedule({ classes }: { classes: MyClass[] }) {
  const today = todayIso();
  const upcoming = classes.filter((c) => c.class_date >= today);
  const past = classes.filter((c) => c.class_date < today).reverse();

  return (
    <section className="card">
      <h2>Upcoming classes</h2>
      {upcoming.length === 0 ? <p className="muted">No classes scheduled.</p> : (
        <ul className="sched">
          {upcoming.map((c) => (
            <li key={`${c.course_id}-${c.cycle_id}-${c.class_no}`}>
              <b>{fmtDate(c.class_date)}</b>, {fmtTime(c.start_time)} to {fmtTime(c.end_time)}: {c.class_title}
              <span className="muted small"> · {c.course_description} · {c.teacher_name}</span>
            </li>
          ))}
        </ul>
      )}
      {past.length > 0 && (
        <details className="panel">
          <summary>Past classes and my attendance ({past.length})</summary>
          <ul className="sched">
            {past.map((c) => (
              <li key={`${c.course_id}-${c.cycle_id}-${c.class_no}`}>
                {fmtDate(c.class_date)}: {c.class_title} <span className="muted small">· {c.course_description}</span>{" "}
                <span className={`pill ${c.attended ? "ok" : "bad"}`}>{c.attended ? "Present" : "Absent"}</span>
              </li>
            ))}
          </ul>
        </details>
      )}
    </section>
  );
}
