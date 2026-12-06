import { useState } from "react";
import AdminCatalog from "../features/administration/AdminCatalog";
import AdminCycles from "../features/administration/AdminCycles";
import AdminOfferings from "../features/administration/AdminOfferings";
import AdminOverview from "../features/administration/AdminOverview";
import AdminPeople from "../features/administration/AdminPeople";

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
      {tab === "overview" && <AdminOverview />}
      {tab === "catalog" && <AdminCatalog />}
      {tab === "cycles" && <AdminCycles />}
      {tab === "offerings" && <AdminOfferings />}
      {tab === "people" && <AdminPeople />}
    </div>
  );
}
