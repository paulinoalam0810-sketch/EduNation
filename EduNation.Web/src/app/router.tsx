import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '../layouts/AppLayout'
import { DashboardPage } from '../features/dashboard/DashboardPage'
import { SectionPlaceholderPage } from '../features/dashboard/SectionPlaceholderPage'
import { StudentsRoute } from '../features/students/StudentsRoute'
import { TeachersRoute } from '../features/teachers/TeachersRoute'
import { AcademicRoute } from '../features/academics/AcademicRoute'
import { CourseSectionsRoute } from '../features/academics/CourseSectionsRoute'
import { InstitutionAcademicSettingsRoute } from '../features/academics/InstitutionAcademicSettingsRoute'
import { EnrollmentsRoute } from '../features/enrollments/EnrollmentsRoute'
import { AttendanceRoute } from '../features/attendance/AttendanceRoute'
import { LoginPage } from '../features/auth/LoginPage'
import { AcceptInvitationPage, ConfirmEmailPage, ForgotPasswordPage, ResetPasswordPage } from '../features/auth/AuthFlowPages'
import { ProtectedRoute } from './ProtectedRoute'

export const router = createBrowserRouter([
  { path: '/login', element: <LoginPage /> },
  { path: '/forgot-password', element: <ForgotPasswordPage /> },
  { path: '/reset-password', element: <ResetPasswordPage /> },
  { path: '/confirm-email', element: <ConfirmEmailPage /> },
  { path: '/accept-invitation', element: <AcceptInvitationPage /> },
  {
    element: <ProtectedRoute />,
    children: [
      {
        element: <AppLayout />,
        children: [
          { index: true, element: <DashboardPage /> },
          { path: 'students', element: <StudentsRoute /> },
          { path: 'teachers', element: <TeachersRoute /> },
          { path: 'academics', element: <AcademicRoute /> },
          { path: 'academics/sections', element: <CourseSectionsRoute /> },
          { path: 'academics/settings', element: <InstitutionAcademicSettingsRoute /> },
          { path: 'enrollments', element: <EnrollmentsRoute /> },
          { path: 'attendance', element: <AttendanceRoute /> },
          { path: 'grades', element: <SectionPlaceholderPage title="Calificaciones" description="Gestiona evaluaciones, calificaciones e informes académicos." /> },
          { path: 'institution', element: <SectionPlaceholderPage title="Institución" description="Configura la información y las preferencias institucionales." /> },
        ],
      },
    ],
  },
])
