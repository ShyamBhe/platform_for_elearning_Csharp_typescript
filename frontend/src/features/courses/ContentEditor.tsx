import { useState } from "react";
import { api } from "../../services/api";
import type { RunFn } from "../../hooks";
import type { CourseDetail, Lesson } from "../../types";
import { LessonForm } from "./LessonForm";

export function ContentEditor({ detail, run }: { detail: CourseDetail; run: RunFn }) {
  const courseId = detail.course.course_id;
  const [moduleTitle, setModuleTitle] = useState("");
  const [addingTo, setAddingTo] = useState<number | null>(null);
  const [editing, setEditing] = useState<Lesson | null>(null);

  async function openEdit(id: number) {
    await run(async () => setEditing(await api.get<Lesson>(`/lessons/${id}`)));
    setAddingTo(null);
  }

  return (
    <div className="stack">
      {detail.modules.length === 0 && <p className="empty">Add a module to start building the course.</p>}
      {detail.modules.map((m) => (
        <section key={m.module_id} className="editor-module">
          <div className="row between">
            <h3>{m.title}</h3>
            <div className="row">
              <button className="btn ghost small" onClick={() => { const t = prompt("Rename module", m.title); if (t) void run(() => api.put(`/modules/${m.module_id}`, { title: t }), "Module renamed."); }}>Rename</button>
              <button className="btn danger small" onClick={() => { if (confirm(`Delete module "${m.title}" and its lessons?`)) void run(() => api.del(`/modules/${m.module_id}`)); }}>Delete</button>
            </div>
          </div>
          <ul>
            {m.lessons.map((l) => (
              <li key={l.lesson_id}>
                {l.title} <span className="muted small">({l.kind})</span>{" "}
                <button className="btn ghost small" onClick={() => openEdit(l.lesson_id)}>Edit</button>{" "}
                <button className="btn danger small" onClick={() => { if (confirm(`Delete lesson "${l.title}"?`)) void run(() => api.del(`/lessons/${l.lesson_id}`)); }}>Delete</button>
              </li>
            ))}
          </ul>
          {editing && editing.module_id === m.module_id && (
            <LessonForm key={editing.lesson_id} initial={editing} onCancel={() => setEditing(null)}
              onSave={async (v) => { const ok = await run(() => api.put(`/lessons/${editing.lesson_id}`, v), "Lesson saved."); if (ok) setEditing(null); return ok; }} />
          )}
          {addingTo === m.module_id ? (
            <LessonForm onCancel={() => setAddingTo(null)}
              onSave={async (v) => { const ok = await run(() => api.post(`/modules/${m.module_id}/lessons`, v), "Lesson added."); if (ok) setAddingTo(null); return ok; }} />
          ) : (
            <button className="btn ghost small" onClick={() => { setAddingTo(m.module_id); setEditing(null); }}>Add lesson</button>
          )}
        </section>
      ))}

      <form className="card" onSubmit={(e) => { e.preventDefault(); void run(async () => { await api.post(`/courses/${courseId}/modules`, { title: moduleTitle }); setModuleTitle(""); }, "Module added."); }}>
        <div className="row" style={{ alignItems: "flex-end" }}>
          <div style={{ flex: 1, minWidth: 220 }}>
            <label htmlFor="mt">New module title</label>
            <input id="mt" value={moduleTitle} onChange={(e) => setModuleTitle(e.target.value)} required />
          </div>
          <button className="btn">Add module</button>
        </div>
      </form>
    </div>
  );
}
