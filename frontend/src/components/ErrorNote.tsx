/*
B. ErrorNote
export const ErrorNote = ({ message }: { message: string }) =>
  <p className="notice error" role="alert">{message}</p>;


This component accepts a property called message.

For example:
<ErrorNote message="Unable to load courses." />


It displays:
Unable to load courses.
*/
export const ErrorNote = ({ message }: { message: string }) => <p className="notice error" role="alert">{message}</p>;
