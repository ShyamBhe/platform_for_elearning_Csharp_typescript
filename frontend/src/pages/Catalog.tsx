import { useState } from "react";
import { api } from "../services/api";
import { useAuth } from "../features/auth/useAuth";
import { Empty, ErrorNote, Loading } from "../components";
import { CourseCard } from "../features/courses/CourseCard";
import { useLoad } from "../hooks";
import type { Category, Cycle, Offering } from "../types";

export default function Catalog() {
  const { user } = useAuth();
  const [q, setQ] = useState("");
  const [categoryId, setCategoryId] = useState("");
  const [cycleId, setCycleId] = useState("");

  const categories = useLoad(() => api.get<Category[]>("/categories"), []);
  const cycles = useLoad(() => api.get<Cycle[]>("/cycles"), []);
  const offerings = useLoad(() => {
    const params = new URLSearchParams();
    if (q) params.set("q", q);
    if (categoryId) params.set("category_id", categoryId);
    if (cycleId) params.set("cycle_id", cycleId);
    const qs = params.toString();
    return api.get<Offering[]>(`/offerings${qs ? `?${qs}` : ""}`);
  }, [q, categoryId, cycleId, user?.id]);

  return (
    <div className="stack">
      <h1>Courses</h1>
      <div className="formgrid">
        <div>
          <label htmlFor="search">Search</label>
          <input id="search" value={q} onChange={(e) => setQ(e.target.value)} placeholder="e.g. Python" />
        </div>
        <div>
          <label htmlFor="cat">Category</label>
          <select id="cat" value={categoryId} onChange={(e) => setCategoryId(e.target.value)}>
            <option value="">All categories</option>
            {categories.data?.map((c) => <option key={c.category_id} value={c.category_id}>{c.category_description}</option>)}
          </select>
        </div>
        <div>
          <label htmlFor="cyc">Cycle</label>
          <select id="cyc" value={cycleId} onChange={(e) => setCycleId(e.target.value)}>
            <option value="">All cycles</option>
            {cycles.data?.map((c) => <option key={c.cycle_id} value={c.cycle_id}>{c.cycle_description}</option>)}
          </select>
        </div>
      </div>

      {offerings.error && <ErrorNote message={offerings.error} />}
      {offerings.loading && !offerings.data && <Loading />}
      {offerings.data?.length === 0 && <Empty>No courses match. Courses appear here once an administrator offers them in a cycle.</Empty>}
      <div className="grid">
        {offerings.data?.map((o) => <CourseCard key={`${o.course_id}-${o.cycle_id}`} offering={o} />)}
      </div>
    </div>
  );
}
