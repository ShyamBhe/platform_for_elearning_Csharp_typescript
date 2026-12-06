import { useState } from "react";
import type { Lesson } from "../../types";

export function LessonForm({ initial, onSave, onCancel }: {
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
