import { Link } from "react-router-dom";
import { api } from "../services/api";
import { useAuth } from "../features/auth/useAuth";
import { Empty, ErrorNote, Loading, PhasePill } from "../components";
import { useLoad } from "../hooks";
import type { Offering } from "../types";
import { fmtDate } from "../utils";

export default function Teach() {
  const { user } = useAuth();
  const { data, error, loading } = useLoad(() => api.get<Offering[]>("/teaching"), []);
  if (loading && !data) return <Loading />;
  if (error) return <ErrorNote message={error} />;

  const courses = Array.from(new Map((data ?? []).map((o) => [o.course_id, o.course_description])));

  return (
    <div className="stack">
      <h1>Teach</h1>
      <p className="muted">
        {user?.role === "admin"
          ? "As an administrator you see every offering. Create courses, cycles and offerings in the Admin area."
          : "These are the courses you are assigned to. An administrator assigns teachers to course offerings."}
      </p>

      {data?.length === 0 && <Empty>You are not assigned to any course yet. Ask an administrator to assign you.</Empty>}

      {data && data.length > 0 && (
        <section className="card">
          <h2>My offerings</h2>
          <div className="table-wrap">
            <table>
              <thead><tr><th>Course</th><th>Cycle</th><th>Dates</th><th>Enrolled</th><th /></tr></thead>
              <tbody>
                {data.map((o) => (
                  <tr key={`${o.course_id}-${o.cycle_id}`}>
                    <td><Link to={`/courses/${o.course_id}`}>{o.course_description}</Link></td>
                    <td>{o.cycle_description}</td>
                    <td>{fmtDate(o.course_start_date)} to {fmtDate(o.course_end_date)} <PhasePill start={o.course_start_date} end={o.course_end_date} /></td>
                    <td>{o.enrolled_count}</td>
                    <td><Link className="btn small" to={`/teach/${o.course_id}/${o.cycle_id}`}>Classes and roster</Link></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}

      {courses.length > 0 && (
        <section className="card">
          <h2>Course content</h2>
          <p className="muted small">Lessons, videos, materials and quizzes belong to the course and are shared by all its cycles.</p>
          <ul>
            {courses.map(([id, description]) => (
              <li key={id}>{description} <Link to={`/teach/${id}/content`}>Edit content</Link></li>
            ))}
          </ul>
        </section>
      )}
    </div>
  );
}
