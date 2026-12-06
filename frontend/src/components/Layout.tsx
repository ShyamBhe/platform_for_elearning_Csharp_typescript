import { NavLink, Outlet, Link } from "react-router-dom";
import { useAuth } from "../features/auth/useAuth";

export function Layout() {
  const { user, logout } = useAuth();
  const staff = user?.role === "teacher" || user?.role === "admin";
  return (
    <>
      <header className="topbar">
        <div className="topbar-in">
          <Link to="/" className="brand">
            Course<b>way</b>
          </Link>
          <nav className="nav" aria-label="Main">
            <NavLink to="/" end>Courses</NavLink>
            {user?.role === "student" && <NavLink to="/my">My learning</NavLink>}
            {staff && <NavLink to="/teach">Teach</NavLink>}
            {user?.role === "admin" && <NavLink to="/admin">Admin</NavLink>}
          </nav>
          <div className="who">
            {user ? (
              <>
                <Link to="/account">{user.name}</Link>
                <span className="pill">{user.role}</span>
                <button className="btn ghost small" onClick={logout}>Sign out</button>
              </>
            ) : (
              <>
                <Link to="/login">Sign in</Link>
                <Link to="/register" className="btn small">Create account</Link>
              </>
            )}
          </div>
        </div>
      </header>
      <main className="page">
        <Outlet />
      </main>
    </>
  );
}
