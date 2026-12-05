import { useState } from "react";
import { Link } from "react-router-dom";
import { api } from "../api";
import { ErrorNote, Loading } from "../components";
import { useLoad } from "../hooks";
import type { AdminStats } from "../types";
import AdminCatalog from "./AdminCatalog";
import AdminCycles from "./AdminCycles";
import AdminOfferings from "./AdminOfferings";
import AdminPeople from "./AdminPeople";

type Tab = "overview" | "catalog" | "cycles" | "offerings" | "people";
const TABS: [Tab, string][] = [
  ["overview", "Overview"], ["catalog", "Courses and categories"], ["cycles", "Cycles"],
  ["offerings", "Offerings and teachers"], ["people", "Teachers and students"],
];

export default function Admin() {
  const [tab, setTab] = useState<Tab>("overview");
  return (
    <div className="stack">
      <h1>Admin dashboard</h1>
      <div className="tabs" role="tablist" style={{ flexWrap: "wrap" }}>
        {TABS.map(([id, label]) => (
          <button key={id} role="tab" aria-selected={tab === id} onClick={() => setTab(id)}>{label}</button>
        ))}
      </div>
      {tab === "overview" && <Overview />}
      {tab === "catalog" && <AdminCatalog />}
      {tab === "cycles" && <AdminCycles />}
      {tab === "offerings" && <AdminOfferings />}
      {tab === "people" && <AdminPeople />}
    </div>
  );
}

function Overview() {
  const { data: s, error, loading } = useLoad(() => api.get<AdminStats>("/admin/stats"), []);
  if (loading && !s) return <Loading />;
  if (error || !s) return <ErrorNote message={error ?? "Could not load stats"} />;

  const cards: [string, number | string][] = [
    ["Students", s.students], ["Teachers", s.teachers], ["Courses", s.courses], ["Cycles", s.cycles],
    ["Course offerings", s.offerings], ["Active enrollments", s.active_enrollments], ["Cancelled enrollments", s.cancelled_enrollments],
    ["Classes held", s.classes_held], ["Upcoming classes", s.upcoming_classes], ["Attendance rate", `${s.attendance_rate}%`],
    ["Lessons completed", s.lessons_completed], ["Quiz pass rate", `${s.quiz_pass_rate}%`],
  ];
  return (
    <div className="stack">
      <div className="stats">
        {cards.map(([label, value]) => (
          <div key={label} className="card stat"><b>{value}</b><span className="muted small">{label}</span></div>
        ))}
      </div>
      <div className="grid">
        <section className="card">
          <h2>Most popular offerings</h2>
          {s.top_offerings.length === 0 ? <p className="muted">No offerings yet.</p> : (
            <table><tbody>
              {s.top_offerings.map((o) => (
                <tr key={`${o.course_id}-${o.cycle_id}`}>
                  <td><Link to={`/courses/${o.course_id}`}>{o.course_description}</Link> <span className="muted small">{o.cycle_id}</span></td>
                  <td>{o.enrolled} enrolled</td>
                </tr>
              ))}
            </tbody></table>
          )}
        </section>
        <section className="card">
          <h2>Newest students</h2>
          {s.recent_students.length === 0 ? <p className="muted">No students yet.</p> : (
            <table><tbody>
              {s.recent_students.map((u) => <tr key={u.student_id}><td>{u.student_name}</td><td className="muted small">{u.student_id}</td></tr>)}
            </tbody></table>
          )}
        </section>
      </div>
    </div>
  );
}
