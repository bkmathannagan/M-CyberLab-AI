import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { AppLayout } from '../../components/layout/AppLayout';
import { AchievementsPage } from '../../features/achievements/pages/AchievementsPage';
import { AdminPage } from '../../features/admin/pages/AdminPage';
import { ForgotPasswordPage } from '../../features/auth/pages/ForgotPasswordPage';
import { LoginPage } from '../../features/auth/pages/LoginPage';
import { RegisterPage } from '../../features/auth/pages/RegisterPage';
import { ResetPasswordPage } from '../../features/auth/pages/ResetPasswordPage';
import { VerifyEmailPage } from '../../features/auth/pages/VerifyEmailPage';
import { CourseDetailPage } from '../../features/courses/pages/CourseDetailPage';
import { CoursesCatalogPage } from '../../features/courses/pages/CoursesCatalogPage';
import { DashboardPage } from '../../features/dashboard/pages/DashboardPage';
import { InstructorStudioPage } from '../../features/instructor/pages/InstructorStudioPage';
import { LabDetailPage } from '../../features/labs/pages/LabDetailPage';
import { LabsCatalogPage } from '../../features/labs/pages/LabsCatalogPage';
import { LandingPage } from '../../features/landing/LandingPage';
import { OrganizationsPage } from '../../features/organizations/pages/OrganizationsPage';
import { ProfilePage } from '../../features/profile/pages/ProfilePage';
import { QuizDetailPage } from '../../features/quizzes/pages/QuizDetailPage';
import { QuizzesCatalogPage } from '../../features/quizzes/pages/QuizzesCatalogPage';
import { TutorPage } from '../../features/tutor/pages/TutorPage';
import { ProtectedRoute } from './ProtectedRoute';

export function AppRouter() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<LandingPage />} />
        <Route path="/login" element={<LoginPage />} />
        <Route path="/register" element={<RegisterPage />} />
        <Route path="/forgot-password" element={<ForgotPasswordPage />} />
        <Route path="/reset-password" element={<ResetPasswordPage />} />
        <Route path="/verify-email" element={<VerifyEmailPage />} />

        <Route element={<ProtectedRoute />}>
          <Route element={<AppLayout />}>
            <Route path="/dashboard" element={<DashboardPage />} />
            <Route path="/courses" element={<CoursesCatalogPage />} />
            <Route path="/courses/:courseId" element={<CourseDetailPage />} />
            <Route path="/labs" element={<LabsCatalogPage />} />
            <Route path="/labs/:labId" element={<LabDetailPage />} />
            <Route path="/quizzes" element={<QuizzesCatalogPage />} />
            <Route path="/quizzes/:quizId" element={<QuizDetailPage />} />
            <Route path="/tutor" element={<TutorPage />} />
            <Route path="/achievements" element={<AchievementsPage />} />
            <Route path="/organizations" element={<OrganizationsPage />} />
            <Route path="/profile" element={<ProfilePage />} />

            <Route element={<ProtectedRoute allowedRoles={['SuperAdmin', 'Admin', 'Instructor']} />}>
              <Route path="/instructor" element={<InstructorStudioPage />} />
            </Route>

            <Route element={<ProtectedRoute allowedRoles={['SuperAdmin', 'Admin']} />}>
              <Route path="/admin" element={<AdminPage />} />
            </Route>
          </Route>
        </Route>

        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </BrowserRouter>
  );
}
