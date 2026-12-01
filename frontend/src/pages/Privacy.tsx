import { Link } from "react-router-dom";
import { useAuth } from "../auth";

export default function PrivacyPage() {
  const { user } = useAuth();
  return (
    <article className="card stack">
      <h1>Privacy information</h1>
      <p>This page describes the data Courseway uses to provide learning features. The site operator should review it, add a privacy contact and retention periods, and obtain jurisdiction-specific legal advice before opening the service to the public.</p>

      <h2>Information stored</h2>
      <ul>
        <li>Account details: email address, display name, role, account status, and email-verification state.</li>
        <li>Learning activity: course enrollments, lesson completion, and quiz scores and attempts.</li>
        <li>Instructor content: courses, modules, lessons, quizzes, questions, and answer choices that instructors create.</li>
        <li>Authentication data: a password hash and short-lived, hashed email-verification or password-reset tokens. Passwords and raw one-time tokens are not stored in plain text.</li>
      </ul>

      <h2>Why it is used</h2>
      <p>Account information is used to sign users in, apply student/instructor/admin permissions, and show relevant course features. Learning records are used to provide enrollment and progress views, quiz results, and administrator statistics. Email addresses are used for account verification and requested password resets.</p>

      <h2>External services and retention</h2>
      <p>When enabled by an operator, an SMTP email provider receives the recipient address and account message. Lessons may link to or embed third-party video providers such as YouTube or Vimeo; opening or playing that content may send data to those providers. Database backups and operational logs may retain information for a period set by the operator. This project does not define a universal retention period or privacy contact; the operator must document both before launch.</p>

      <h2>Your data</h2>
      <p>Signed-in users can download an export of their account, learning activity, and instructor-created course content, or request deletion from the My data page. Deleting an account removes its enrollments, lesson progress, and quiz attempts. Instructor accounts must contact an administrator to transfer or remove their courses first; administrator accounts must be managed by another administrator. Backups may retain copies until those backups expire.</p>
      {user ? <Link className="btn" to="/account/privacy">Open My data</Link> : <p><Link to="/login">Sign in</Link> to access account data tools.</p>}
    </article>
  );
}
