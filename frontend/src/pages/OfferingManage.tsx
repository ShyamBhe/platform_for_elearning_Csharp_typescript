import { useState } from "react";
import { Link, useParams } from "react-router-dom";
import { api } from "../services/api";
import { ErrorNote, Loading, PhasePill } from "../components";
import { ClassList } from "../features/attendance/ClassList";
import { RosterTable } from "../features/attendance/RosterTable";
import { useLoad } from "../hooks";
import type { Offering } from "../types";
import { fmtDate } from "../utils";

type Tab = "roster" | "classes";

export default function OfferingManage() {
  const { courseId, cycleId } = useParams();
  const offering = useLoad(() => api.get<Offering>(`/offerings/${courseId}/${cycleId}`), [courseId, cycleId]);
  const [tab, setTab] = useState<Tab>("classes");

  if (offering.loading && !offering.data) return <Loading />;
  if (offering.error || !offering.data) return <ErrorNote message={offering.error ?? "Offering not found"} />;
  const o = offering.data;

  return (
    <div className="stack">
      <p><Link to="/teach">All my offerings</Link></p>
      <div>
        <h1>{o.course_description}</h1>
        <div className="meta">
          <span>{o.cycle_description}</span>
          <span>{fmtDate(o.course_start_date)} to {fmtDate(o.course_end_date)}</span>
          <PhasePill start={o.course_start_date} end={o.course_end_date} />
          <span>{o.enrolled_count} enrolled</span>
          <Link to={`/teach/${o.course_id}/content`}>Edit course content</Link>
        </div>
      </div>

      <div className="tabs" role="tablist">
        <button role="tab" aria-selected={tab === "classes"} onClick={() => setTab("classes")}>Classes and attendance</button>
        <button role="tab" aria-selected={tab === "roster"} onClick={() => setTab("roster")}>Roster and progress</button>
      </div>

      {tab === "roster" && <RosterTable courseId={o.course_id} cycleId={o.cycle_id} />}
      {tab === "classes" && <ClassList offering={o} />}
    </div>
  );
}
