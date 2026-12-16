import { Route, Routes } from "react-router-dom";
import { Layout } from "./components";
import { RequireAuth } from "./features/auth/RequireAuth";
import Account from "./pages/Account";
import Admin from "./pages/Admin";
import AuthPage from "./pages/AuthPage";
import Catalog from "./pages/Catalog";
import CourseEditor from "./pages/CourseEditor";
import CourseView from "./pages/CourseView";
import ForgotPassword from "./pages/ForgotPassword";
import Learn from "./pages/Learn";
import MyLearning from "./pages/MyLearning";
import OfferingManage from "./pages/OfferingManage";
import QuizPage from "./pages/QuizPage";
import ResetPassword from "./pages/ResetPassword";
import Teach from "./pages/Teach";
import VerifyEmail from "./pages/VerifyEmail";

export default function App() {
  return (
    <Routes>
      <Route element={<Layout />}>
        <Route index element={<Catalog />} />
        <Route path="login" element={<AuthPage mode="login" />} />
        <Route path="register" element={<AuthPage mode="register" />} />
        <Route path="forgot-password" element={<ForgotPassword />} />
        <Route path="reset-password" element={<ResetPassword />} />
        <Route path="verify-email" element={<VerifyEmail />} />
        <Route path="courses/:courseId" element={<CourseView />} />
        <Route path="learn/:courseId/:lessonId?" element={<RequireAuth><Learn /></RequireAuth>} />
        <Route path="quizzes/:quizId" element={<RequireAuth><QuizPage /></RequireAuth>} />
        <Route path="account" element={<RequireAuth><Account /></RequireAuth>} />
        <Route path="my" element={<RequireAuth roles={["student"]}><MyLearning /></RequireAuth>} />
        <Route path="teach" element={<RequireAuth roles={["teacher", "admin"]}><Teach /></RequireAuth>} />
        <Route path="teach/:courseId/content" element={<RequireAuth roles={["teacher", "admin"]}><CourseEditor /></RequireAuth>} />
        <Route path="teach/:courseId/:cycleId" element={<RequireAuth roles={["teacher", "admin"]}><OfferingManage /></RequireAuth>} />
        <Route path="admin" element={<RequireAuth roles={["admin"]}><Admin /></RequireAuth>} />
        <Route path="*" element={<p>Page not found.</p>} />
      </Route>
    </Routes>
  );
}
