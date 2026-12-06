import { Navigate } from "react-router-dom";
import type { ReactNode } from "react";
import { Loading } from "../../components/Loading";
import type { Role } from "../../types";
import { useAuth } from "./useAuth";

/*
Most read: RequireAuth is a React component that checks whether someone is allowed to access a page.

For example, in Courseway:
- A student can access student pages.
- A teacher can access teacher pages.
- An admin can access admin pages.
- Someone who is not logged in must go to the login page.
Think of it as a security guard at the entrance of a building.

without typescript, 

function RequireAuth(props) {
  const roles = props.roles;
  const children = props.children;
}
  React allows us to use a shorter syntax called destructuring:
  function RequireAuth({ roles, children }) {
}

Take the roles property from the props object.
Take the children property from the props object.

Finally after adding  types: the code becomes,
The part after the colon defines the types of the properties.
Code	Meaning
roles?	Optional property
Role[]	Array of Role values
children	Content placed inside the component
ReactNode	React-renderable content


Remember your types (now in types/user.ts):
export type Role = "student" | "teacher" | "admin";
Therefore:
roles?: Role[];


Means that roles can contain an array such as:
["admin"]


Or:
["teacher", "admin"]


The ? means you do not have to provide it.
3. Understand the actual logic
Now let's examine the function body.
*/
export function RequireAuth({ roles, children }: { roles?: Role[]; children: ReactNode }) {
  /*
  This calls your custom useAuth() hook.

It retrieves two values:
- user: the currently logged-in user, or null if nobody is logged in. loading whether the authentication information is still Loading
  */
  const { user, loading } = useAuth();
  if (loading) return <Loading />;
  /*
  This means:
- !user means there is no logged-in user.
- <Navigate> is a React Router component.
- to="/login" redirects the user to the login page.

- replace replaces the current browser history entry.
roles checks whether allowed roles were provided.
roles.includes(user.role) checks whether the user's role exists in that array.
! reverses the result.
  */
  if (!user) return <Navigate to="/login" replace />;
  if (roles && !roles.includes(user.role)) 
    return <Navigate to="/" replace />;
  /*
  For example:
roles = ["admin"];
user.role = "student";
  Then:
roles.includes(user.role)


Returns false, because "student" is not in ["admin"].

Therefore, the user is redirected to /.

Finally:
return <>{children}</>;


If all checks pass, display the requested page.

  */
  return <>{children}</>;
}
