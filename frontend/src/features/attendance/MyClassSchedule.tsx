import type { MyClass } from "../../types";
import { fmtDate, fmtTime, todayIso } from "../../utils";

function escapeCalendarText(value: string): string {
  return value
    .replace(/\\/g, "\\\\")
    .replace(/\r\n|\r|\n/g, "\\n")
    .replace(/,/g, "\\,")
    .replace(/;/g, "\\;");
}

function calendarDateTime(date: string, time: string): string {
  return `${date.replace(/-/g, "")}T${time.replace(/:/g, "").slice(0, 6).padEnd(6, "0")}`;
}

function downloadCalendar(classes: MyClass[]) {
  const stamp = new Date().toISOString().replace(/[-:]/g, "").replace(/\.\d{3}/, "");
  const events = classes.flatMap((c) => [
    "BEGIN:VEVENT",
    `UID:${encodeURIComponent(c.course_id)}-${encodeURIComponent(c.cycle_id)}-${c.class_no}@courseway.local`,
    `DTSTAMP:${stamp}`,
    `DTSTART:${calendarDateTime(c.class_date, c.start_time)}`,
    `DTEND:${calendarDateTime(c.class_date, c.end_time)}`,
    `SUMMARY:${escapeCalendarText(c.class_title)}`,
    `DESCRIPTION:${escapeCalendarText(`${c.course_description} — Teacher: ${c.teacher_name}`)}`,
    "END:VEVENT",
  ]);
  const content = [
    "BEGIN:VCALENDAR",
    "VERSION:2.0",
    "PRODID:-//Courseway//Class Schedule//EN",
    "CALSCALE:GREGORIAN",
    ...events,
    "END:VCALENDAR",
    "",
  ].join("\r\n");
  const url = URL.createObjectURL(new Blob([content], { type: "text/calendar;charset=utf-8" }));
  const link = document.createElement("a");
  link.href = url;
  link.download = "courseway-upcoming-classes.ics";
  document.body.appendChild(link);
  link.click();
  link.remove();
  window.setTimeout(() => URL.revokeObjectURL(url), 1000);
}

/** A student's upcoming classes, plus a collapsible list of past classes with their attendance. */
export function MyClassSchedule({ classes }: { classes: MyClass[] }) {
  const today = todayIso();
  const upcoming = classes.filter((c) => c.class_date >= today);
  const past = classes.filter((c) => c.class_date < today).reverse();

  return (
    <section className="card">
      <div className="row between">
        <h2>Upcoming classes</h2>
        {upcoming.length > 0 && (
          <button className="btn ghost" type="button" onClick={() => downloadCalendar(upcoming)}>
            Add to calendar
          </button>
        )}
      </div>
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
