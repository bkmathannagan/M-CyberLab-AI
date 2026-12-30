import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom';
import { AppLayout } from '../../components/layout/AppLayout';
import { AdminPage } from '../../features/admin/pages/AdminPage';
import { LoginPage } from '../../features/auth/pages/LoginPage';
import { RegisterPage } from '../../features/auth/pages/RegisterPage';
import { CourseDetailPage } from '../../features/courses/pages/CourseDetailPage';
import { CoursesCatalogPage } from '../../features/courses/pages/CoursesCatalogPage';
import { DashboardPage } from '../../features/dashboard/pages/DashboardPage';
import { LabDetailPage } from '../../features/labs/pages/LabDetailPage';
import { LabsCatalogPage } from '../../features/labs/pages/LabsCatalogPage';
import { LandingPage } from '../../features/landing/LandingPage';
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
            <Route path="/profile" element={<ProfilePage />} />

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
