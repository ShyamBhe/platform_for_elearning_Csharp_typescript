import { useEffect, useState, type FormEvent } from "react";
import { Link, useParams } from "react-router-dom";
import { api } from "../api";
import { ErrorNote, Feedback, Loading } from "../components";
import { useLoad, useRun } from "../hooks";
import type { Category, CourseDetail, Lesson, Quiz, QuizDraft } from "../types";
import QuizBuilder from "./QuizBuilder";

type Tab = "details" | "content" | "quizzes";
type Run = (fn: () => Promise<unknown>, ok?: string) => Promise<boolean>;

/** Teachers (assigned to the course) and admins edit the course page, lessons, materials and quizzes here. */
export default function CourseEditor() {
  const { courseId } = useParams();
  const { data: detail, error, loading, reload } = useLoad(() => api.get<CourseDetail>(`/courses/${courseId}`), [courseId]);
  const { run, error: actionError, message } = useRun(reload);
  const [tab, setTab] = useState<Tab>("details");

  if (loading && !detail) return <Loading />;
  if (error || !detail) return <ErrorNote message={error ?? "Course not found"} />;

  return (
    <div className="stack">
      <p><Link to="/teach">Back to Teach</Link> · <Link to={`/courses/${detail.course.course_id}`}>View course page</Link></p>
      <h1>{detail.course.course_description}</h1>
      <Feedback error={actionError} message={message} />

      <div className="tabs" role="tablist">
        {(["details", "content", "quizzes"] as Tab[]).map((t) => (
          <button key={t} role="tab" aria-selected={tab === t} onClick={() => setTab(t)}>
            {t === "details" ? "Course details" : t === "content" ? "Lessons and materials" : "Quizzes"}
          </button>
        ))}
      </div>

      {tab === "details" && <Details detail={detail} run={run} />}
      {tab === "content" && <Content detail={detail} run={run} />}
      {tab === "quizzes" && <Quizzes detail={detail} run={run} />}
    </div>
  );
}

function Details({ detail, run }: { detail: CourseDetail; run: Run }) {
  const c = detail.course;
  const categories = useLoad(() => api.get<Category[]>("/categories"), []);
  const [description, setDescription] = useState(c.course_description);
  const [abstract, setAbstract] = useState(c.abstract);
  const [bibliography, setBibliography] = useState(c.bibliography);
  const [categoryId, setCategoryId] = useState(c.category_id);
  useEffect(() => {
    setDescription(c.course_description); setAbstract(c.abstract); setBibliography(c.bibliography); setCategoryId(c.category_id);
  }, [c]);

  function save(e: FormEvent) {
    e.preventDefault();
    void run(() => api.put(`/courses/${c.course_id}`, {
      course_description: description, abstract, bibliography, category_id: categoryId,
    }), "Course details saved.");
  }

  return (
    <form className="card" onSubmit={save}>
      <p className="muted small">Course code: <b>{c.course_id}</b></p>
      <div className="field">
        <label htmlFor="d">Title</label>
        <input id="d" value={description} onChange={(e) => setDescription(e.target.value)} required maxLength={100} />
      </div>
      <div className="field">
        <label htmlFor="cat">Category</label>
        <select id="cat" value={categoryId} onChange={(e) => setCategoryId(e.target.value)}>
          {categories.data?.map((k) => <option key={k.category_id} value={k.category_id}>{k.category_description}</option>)}
        </select>
      </div>
      <div className="field">
        <label htmlFor="a">Abstract (up to 1000 characters)</label>
        <textarea id="a" value={abstract} onChange={(e) => setAbstract(e.target.value)} maxLength={1000} />
      </div>
      <div className="field">
        <label htmlFor="b">Bibliography (up to 1000 characters)</label>
        <textarea id="b" value={bibliography} onChange={(e) => setBibliography(e.target.value)} maxLength={1000} />
      </div>
      <p style={{ marginTop: "1.25rem" }}><button className="btn">Save details</button></p>
    </form>
  );
}

function LessonForm({ initial, onSave, onCancel }: {
  initial?: Lesson;
  onSave: (v: { title: string; kind: "video" | "reading"; video_url: string | null; body: string; resource_url: string | null }) => Promise<boolean>;
  onCancel: () => void;
}) {
  const [title, setTitle] = useState(initial?.title ?? "");
  const [kind, setKind] = useState<"video" | "reading">(initial?.kind ?? "reading");
  const [video, setVideo] = useState(initial?.video_url ?? "");
  const [body, setBody] = useState(initial?.body ?? "");
  const [resource, setResource] = useState(initial?.resource_url ?? "");

  return (
    <form className="card indent" onSubmit={(e) => { e.preventDefault(); void onSave({ title, kind, video_url: kind === "video" && video ? video : null, body, resource_url: resource || null }); }}>
      <div className="field">
        <label htmlFor="lt">Lesson title</label>
        <input id="lt" value={title} onChange={(e) => setTitle(e.target.value)} required />
      </div>
      <div className="field">
        <label htmlFor="lk">Type</label>
        <select id="lk" value={kind} onChange={(e) => setKind(e.target.value as "video" | "reading")}>
          <option value="reading">Reading</option>
          <option value="video">Video</option>
        </select>
      </div>
      {kind === "video" && (
        <div className="field">
          <label htmlFor="lv">Video link (YouTube, Vimeo or .mp4)</label>
          <input id="lv" type="url" value={video} onChange={(e) => setVideo(e.target.value)} />
        </div>
      )}
      <div className="field">
        <label htmlFor="lb">Lesson text</label>
        <textarea id="lb" value={body} onChange={(e) => setBody(e.target.value)} />
      </div>
      <div className="field">
        <label htmlFor="lr">Learning material link, such as a PDF or slides (optional)</label>
        <input id="lr" type="url" value={resource} onChange={(e) => setResource(e.target.value)} placeholder="https://…/slides.pdf" />
      </div>
      <div className="row" style={{ marginTop: "1rem" }}>
        <button className="btn small">Save lesson</button>
        <button type="button" className="btn ghost small" onClick={onCancel}>Cancel</button>
      </div>
    </form>
  );
}

function Content({ detail, run }: { detail: CourseDetail; run: Run }) {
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

function Quizzes({ detail, run }: { detail: CourseDetail; run: Run }) {
  const courseId = detail.course.course_id;
  const [mode, setMode] = useState<"list" | "new" | { edit: Quiz }>("list");

  async function startEdit(id: number) {
    await run(async () => setMode({ edit: await api.get<Quiz>(`/quizzes/${id}`) }));
  }

  if (mode !== "list") {
    const editing = mode === "new" ? null : mode.edit;
    return (
      <QuizBuilder
        initial={editing ? {
          title: editing.title, pass_mark: editing.pass_mark,
          questions: editing.questions.map((q) => ({ text: q.text, choices: q.choices.map((ch) => ({ text: ch.text, is_correct: !!ch.is_correct })) })),
        } : undefined}
        onCancel={() => setMode("list")}
        onSave={async (draft: QuizDraft) => {
          if (editing) await api.put(`/quizzes/${editing.quiz_id}`, draft);
          else await api.post(`/courses/${courseId}/quizzes`, draft);
          setMode("list");
          await run(async () => undefined, "Quiz saved.");
        }}
      />
    );
  }

  return (
    <div className="stack">
      {detail.quizzes.length === 0 && <p className="empty">No quizzes yet.</p>}
      {detail.quizzes.map((q) => (
        <div key={q.quiz_id} className="card row between">
          <span>{q.title} <span className="muted small">(pass mark {q.pass_mark}%)</span></span>
          <span className="row">
            <button className="btn ghost small" onClick={() => startEdit(q.quiz_id)}>Edit</button>
            <button className="btn danger small" onClick={() => { if (confirm(`Delete quiz "${q.title}" and all attempts?`)) void run(() => api.del(`/quizzes/${q.quiz_id}`)); }}>Delete</button>
          </span>
        </div>
      ))}
      <button className="btn" onClick={() => setMode("new")}>New quiz</button>
    </div>
  );
}
