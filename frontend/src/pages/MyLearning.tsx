import { Link } from "react-router-dom";
import { api } from "../services/api";
import { Empty, ErrorNote, Feedback, Loading } from "../components";
import { MyClassSchedule } from "../features/attendance/MyClassSchedule";
import { EnrollmentCard } from "../features/learning/EnrollmentCard";
import { useLoad, useRun } from "../hooks";
import type { MyClass, MyEnrollment } from "../types";

export default function MyLearning() {
  const enrollments = useLoad(() => api.get<MyEnrollment[]>("/me/enrollments"), []);
  const classes = useLoad(() => api.get<MyClass[]>("/me/classes"), []);
  const { run, error: actionError, message } = useRun(() => {
    enrollments.reload();
    classes.reload();
  });

  if (enrollments.loading && !enrollments.data) return <Loading />;
  if (enrollments.error) return <ErrorNote message={enrollments.error} />;

  function cancel(e: MyEnrollment) {
    const reason = prompt(`Cancel "${e.course_description}"? Tell us why (optional)`);
    if (reason === null) return;
    void run(() => api.post(`/enrollments/${e.course_id}/${e.cycle_id}/cancel`, { reason }), "Enrollment cancelled.");
  }

  return (
    <div className="stack">
      <h1>My learning</h1>
      <Feedback error={actionError} message={message} />
      {enrollments.data?.length === 0 && <Empty>You have not enrolled in a course yet. <Link to="/">Browse courses</Link></Empty>}

      <div className="grid">
        {enrollments.data?.map((e) => (
          <EnrollmentCard key={`${e.course_id}-${e.cycle_id}`} enrollment={e} onCancel={cancel} />
        ))}
      </div>

      <MyClassSchedule classes={classes.data ?? []} />
    </div>
  );
}
