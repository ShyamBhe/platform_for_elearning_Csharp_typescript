import { useState, type FormEvent } from "react";
import type { ClassItem, TeacherRef } from "../../types";
import { toApiTime } from "../../utils";

export function ClassForm({ initial, teachers, defaultTeacherId, onSave, onCancel }: {
  initial?: ClassItem;
  teachers: TeacherRef[];
  defaultTeacherId: string;
  onSave: (v: { class_title: string; class_date: string; start_time: string; end_time: string; teacher_id: string }) => Promise<boolean>;
  onCancel?: () => void;
}) {
  const [title, setTitle] = useState(initial?.class_title ?? "");
  const [date, setDate] = useState(initial?.class_date ?? "");
  const [start, setStart] = useState(initial?.start_time.slice(0, 5) ?? "09:00");
  const [end, setEnd] = useState(initial?.end_time.slice(0, 5) ?? "10:30");
  const [teacher, setTeacher] = useState(initial?.teacher_id ?? defaultTeacherId);

  async function submit(e: FormEvent) {
    e.preventDefault();
    const ok = await onSave({ class_title: title, class_date: date, start_time: toApiTime(start), end_time: toApiTime(end), teacher_id: teacher });
    if (ok && !initial) setTitle("");
  }

  return (
    <form className="card" onSubmit={submit}>
      <div className="formgrid">
        <div className="wide">
          <label htmlFor="ct">Class title</label>
          <input id="ct" value={title} onChange={(e) => setTitle(e.target.value)} required maxLength={100} />
        </div>
        <div>
          <label htmlFor="cd">Date</label>
          <input id="cd" type="date" value={date} onChange={(e) => setDate(e.target.value)} required />
        </div>
        <div>
          <label htmlFor="cs">Starts</label>
          <input id="cs" type="time" value={start} onChange={(e) => setStart(e.target.value)} required />
        </div>
        <div>
          <label htmlFor="ce">Ends</label>
          <input id="ce" type="time" value={end} onChange={(e) => setEnd(e.target.value)} required />
        </div>
        <div>
          <label htmlFor="cu">Teacher</label>
          <select id="cu" value={teacher} onChange={(e) => setTeacher(e.target.value)} required>
            {teachers.map((t) => <option key={t.teacher_id} value={t.teacher_id}>{t.teacher_name}</option>)}
          </select>
        </div>
      </div>
      <div className="actions" style={{ marginTop: "1rem" }}>
        <button className="btn small">{initial ? "Save class" : "Add class"}</button>
        {onCancel && <button type="button" className="btn ghost small" onClick={onCancel}>Cancel</button>}
      </div>
    </form>
  );
}
