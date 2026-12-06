import type { ReactNode } from "react";

export const Empty = ({ children }: { children: ReactNode }) => <div className="empty">{children}</div>;
/*This component accepts children, meaning whatever content you put between its opening and closing tags.

For example:
<Empty>
  You are not assigned to any course yet.
</Empty>


It displays that message inside a <div>.
*/
