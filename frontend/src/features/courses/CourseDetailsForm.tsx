import { useEffect, useState, type FormEvent } from "react";
import { api } from "../../services/api";
import { useLoad, type RunFn } from "../../hooks";
import type { Category, CourseDetail } from "../../types";

export function CourseDetailsForm({ detail, run }: { detail: CourseDetail; run: RunFn }) {
  const c = detail.course;
  const categories = useLoad(() => api.get<Category[]>("/categories"), []);
  const [description, setDescription] = useState(c.course_description);
  const [abstract, setAbstract] = useState(c.abstract);
  const [bibliography, setBibliography] = useState(c.bibliography);
  const [categoryId, setCategoryId] = useState(c.category_id);
  const [savedValues, setSavedValues] = useState({
    description: c.course_description,
    abstract: c.abstract,
    bibliography: c.bibliography,
    categoryId: c.category_id,
  });
  const [saving, setSaving] = useState(false);
  useEffect(() => {
    setDescription(c.course_description); setAbstract(c.abstract); setBibliography(c.bibliography); setCategoryId(c.category_id);
    setSavedValues({
      description: c.course_description,
      abstract: c.abstract,
      bibliography: c.bibliography,
      categoryId: c.category_id,
    });
  }, [c]);

  const hasChanges = description !== savedValues.description
    || abstract !== savedValues.abstract
    || bibliography !== savedValues.bibliography
    || categoryId !== savedValues.categoryId;

  async function save(e: FormEvent) {
    e.preventDefault();
    setSaving(true);
    try {
      const submitted = {
        description: description.trim(),
        abstract,
        bibliography,
        categoryId,
      };
      const saved = await run(() => api.put(`/courses/${c.course_id}`, {
        course_description: description, abstract, bibliography, category_id: categoryId,
      }), "Course details saved.");
      if (saved) {
        setDescription(submitted.description);
        setSavedValues(submitted);
      }
    } finally {
      setSaving(false);
    }
  }

  return (
    <form className="card" onSubmit={save}>
      <p className="muted small">Course code: <b>{c.course_id}</b></p>
      <div className="field">
        <label htmlFor="d">Title</label>
        <input id="d" value={description} onChange={(e) => setDescription(e.target.value)} required maxLength={100} disabled={saving} />
      </div>
      <div className="field">
        <label htmlFor="cat">Category</label>
        <select id="cat" value={categoryId} onChange={(e) => setCategoryId(e.target.value)} disabled={saving}>
          {categories.data?.map((k) => <option key={k.category_id} value={k.category_id}>{k.category_description}</option>)}
        </select>
      </div>
      <div className="field">
        <label htmlFor="a">Abstract (up to 1000 characters)</label>
        <textarea id="a" value={abstract} onChange={(e) => setAbstract(e.target.value)} maxLength={1000} disabled={saving} />
      </div>
      <div className="field">
        <label htmlFor="b">Bibliography (up to 1000 characters)</label>
        <textarea id="b" value={bibliography} onChange={(e) => setBibliography(e.target.value)} maxLength={1000} disabled={saving} />
      </div>
      {hasChanges && (
        <p style={{ marginTop: "1.25rem" }}>
          <button className="btn" disabled={saving}>{saving ? "Saving..." : "Save details"}</button>
        </p>
      )}
    </form>
  );
}
