import { useState, type FormEvent } from "react";
import { Link } from "react-router-dom";
import { api } from "../../services/api";
import { ErrorNote, Feedback, Loading } from "../../components";
import { useLoad, useRun } from "../../hooks";
import type { Category, CourseListItem } from "../../types";

export default function AdminCatalog() {
  return (
    <div className="stack">
      <Categories />
      <Courses />
    </div>
  );
}

function Categories() {
  const { data, error, loading, reload } = useLoad(() => api.get<Category[]>("/categories"), []);
  const { run, error: actionError, message } = useRun(reload);
  const [id, setId] = useState("");
  const [description, setDescription] = useState("");

  async function add(e: FormEvent) {
    e.preventDefault();
    if (await run(() => api.post("/categories", { category_id: id, category_description: description }), "Category added.")) {
      setId(""); setDescription("");
    }
  }

  return (
    <section className="card stack">
      <h2>Categories</h2>
      <Feedback error={actionError} message={message} />
      {loading && !data && <Loading />}
      {error && <ErrorNote message={error} />}
      {data && (
        <div className="table-wrap">
          <table>
            <thead><tr><th>Code</th><th>Description</th><th>Courses</th><th /></tr></thead>
            <tbody>
              {data.map((c) => (
                <tr key={c.category_id}>
                  <td>{c.category_id}</td><td>{c.category_description}</td><td>{c.course_count}</td>
                  <td>
                    <div className="actions">
                      <button className="btn ghost small" onClick={() => {
                        const d = prompt("New description", c.category_description);
                        if (d) void run(() => api.put(`/categories/${c.category_id}`, { category_description: d }), "Category renamed.");
                      }}>Rename</button>
                      <button className="btn danger small" onClick={() => {
                        if (confirm(`Delete category "${c.category_description}"?`)) void run(() => api.del(`/categories/${c.category_id}`), "Category deleted.");
                      }}>Delete</button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <form onSubmit={add}>
        <div className="formgrid">
          <div>
            <label htmlFor="kid">Code (max 10: letters, digits, - _)</label>
            <input id="kid" value={id} onChange={(e) => setId(e.target.value)} required maxLength={10} pattern="[A-Za-z0-9_\-]{1,10}" />
          </div>
          <div>
            <label htmlFor="kd">Description</label>
            <input id="kd" value={description} onChange={(e) => setDescription(e.target.value)} required maxLength={100} />
          </div>
          <div><button className="btn">Add category</button></div>
        </div>
      </form>
    </section>
  );
}

function Courses() {
  const courses = useLoad(() => api.get<CourseListItem[]>("/courses"), []);
  const categories = useLoad(() => api.get<Category[]>("/categories"), []);
  const { run, error: actionError, message } = useRun(courses.reload);
  const [id, setId] = useState("");
  const [description, setDescription] = useState("");
  const [categoryId, setCategoryId] = useState("");
  const [abstract, setAbstract] = useState("");
  const [bibliography, setBibliography] = useState("");

  async function add(e: FormEvent) {
    e.preventDefault();
    const category = categoryId || categories.data?.[0]?.category_id || "";
    if (await run(() => api.post("/courses", {
      course_id: id, course_description: description, abstract, bibliography, category_id: category,
    }), "Course created. Offer it in a cycle so students can see it.")) {
      setId(""); setDescription(""); setAbstract(""); setBibliography("");
    }
  }

  return (
    <section className="card stack">
      <h2>Courses</h2>
      <Feedback error={actionError} message={message} />
      {courses.loading && !courses.data && <Loading />}
      {courses.error && <ErrorNote message={courses.error} />}
      {courses.data && (
        <div className="table-wrap">
          <table>
            <thead><tr><th>Code</th><th>Title</th><th>Category</th><th>Offerings</th><th /></tr></thead>
            <tbody>
              {courses.data.map((c) => (
                <tr key={c.course_id}>
                  <td>{c.course_id}</td><td>{c.course_description}</td><td>{c.category_description}</td><td>{c.offering_count}</td>
                  <td>
                    <div className="actions">
                      <Link className="btn ghost small" to={`/teach/${c.course_id}/content`}>Edit content</Link>
                      <button className="btn danger small" onClick={() => {
                        if (confirm(`Delete course "${c.course_description}" with all its lessons and quizzes?`)) void run(() => api.del(`/courses/${c.course_id}`), "Course deleted.");
                      }}>Delete</button>
                    </div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {categories.data?.length === 0 && <p className="notice">Create a category first. Every course belongs to one.</p>}
      <form onSubmit={add}>
        <h3>New course</h3>
        <div className="formgrid">
          <div>
            <label htmlFor="cid">Code (max 10)</label>
            <input id="cid" value={id} onChange={(e) => setId(e.target.value)} required maxLength={10} pattern="[A-Za-z0-9_\-]{1,10}" />
          </div>
          <div>
            <label htmlFor="cdesc">Title</label>
            <input id="cdesc" value={description} onChange={(e) => setDescription(e.target.value)} required maxLength={100} />
          </div>
          <div>
            <label htmlFor="ccat">Category</label>
            <select id="ccat" value={categoryId || categories.data?.[0]?.category_id || ""} onChange={(e) => setCategoryId(e.target.value)} required>
              {categories.data?.map((k) => <option key={k.category_id} value={k.category_id}>{k.category_description}</option>)}
            </select>
          </div>
          <div className="wide">
            <label htmlFor="cabs">Abstract</label>
            <textarea id="cabs" value={abstract} onChange={(e) => setAbstract(e.target.value)} maxLength={1000} />
          </div>
          <div className="wide">
            <label htmlFor="cbib">Bibliography</label>
            <textarea id="cbib" value={bibliography} onChange={(e) => setBibliography(e.target.value)} maxLength={1000} />
          </div>
        </div>
        <p><button className="btn" disabled={categories.data?.length === 0}>Create course</button></p>
      </form>
    </section>
  );
}
