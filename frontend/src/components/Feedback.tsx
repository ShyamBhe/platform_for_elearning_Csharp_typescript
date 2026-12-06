import { ErrorNote } from "./ErrorNote";

/** Shows the result of the last action (see useRun). */

/*

It receives two properties:
- error: an error message, or null.
- message: a success message, or null.
What does string | null mean?

It means the value can be either a string or null.

For example: If message contains a value, display the paragraph.
export function Feedback({ error, message }: { error: string | null; message: string | null })


If message is null, do not display it.
For example, if:
message = "Course saved successfully!";


The browser displays:
 Course saved successfully!

Now consider the error:
{error && <ErrorNote message={error} />}


If error contains a message, it uses the previously defined ErrorNote component to display it.

For example:
error = "Unable to save course.";


The browser displays an error message.
 Unable to save course.

Important: Both messages can be displayed at the same time if both properties contain strings.
*/
export function Feedback({ error, message }: { error: string | null; message: string | null }) {
  return (
    <>
      {message && <p className="notice ok" role="status">{message}</p>}
      {error && <ErrorNote message={error} />}
    </>
  );
}
