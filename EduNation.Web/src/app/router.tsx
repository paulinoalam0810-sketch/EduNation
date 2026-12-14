import { createBrowserRouter } from 'react-router-dom'
import { AppLayout } from '../layouts/AppLayout'
import { DashboardPage } from '../features/dashboard/DashboardPage'
import { StudentsRoute } from '../features/students/StudentsRoute'
import { TeachersRoute } from '../features/teachers/TeachersRoute'
import { AcademicRoute } from '../features/academics/AcademicRoute'
import { CourseSectionsRoute } from '../features/academics/CourseSectionsRoute'
import { CourseSchedulesPage } from '../features/academics/CourseSchedulesPage'
import { InstitutionAcademicSettingsRoute } from '../features/academics/InstitutionAcademicSettingsRoute'
import { EnrollmentsRoute } from '../features/enrollments/EnrollmentsRoute'
import { AttendanceRoute } from '../features/attendance/AttendanceRoute'
import { GradesRoute } from '../features/grades/GradesRoute'
import { DocumentsPage } from '../features/documents/DocumentsPage'
import { PrivacyPage } from '../features/privacy/PrivacyPage'
import { FinancePage } from '../features/finance/FinancePage'
import { ReportsPage } from '../features/reports/ReportsPage'
import { MessagesPage } from '../features/messages/MessagesPage'
import { LoginPage } from '../features/auth/LoginPage'
import { AcceptInvitationPage, ConfirmEmailPage, ForgotPasswordPage, ResetPasswordPage } from '../features/auth/AuthFlowPages'
import { InstitutionMembersRoute } from '../features/institutions/InstitutionMembersRoute'
import { InstitutionSettingsRoute } from '../features/institutions/InstitutionSettingsRoute'
import { InstitutionRolesRoute } from '../features/institutions/InstitutionRolesRoute'
import { ProtectedRoute } from './ProtectedRoute'
import { StaffRoute } from './StaffRoute'
import { MessagingRoute } from './MessagingRoute'
import { SuperAdminPage } from '../features/superadmin/SuperAdminPage'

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
          { path: 'superadmin', element: <SuperAdminPage /> },
          { path: 'documents', element: <DocumentsPage /> },
          { path: 'privacy', element: <PrivacyPage /> },
          {
            element: <StaffRoute />,
            children: [
              { path: 'students', element: <StudentsRoute /> },
              { path: 'teachers', element: <TeachersRoute /> },
              { path: 'academics', element: <AcademicRoute /> },
              { path: 'academics/sections', element: <CourseSectionsRoute /> },
              { path: 'academics/schedules', element: <CourseSchedulesPage /> },
              { path: 'academics/settings', element: <InstitutionAcademicSettingsRoute /> },
              { path: 'enrollments', element: <EnrollmentsRoute /> },
              { path: 'attendance', element: <AttendanceRoute /> },
              { path: 'grades', element: <GradesRoute /> },
              { path: 'reports', element: <ReportsPage /> },
              { path: 'finance', element: <FinancePage /> },
              { path: 'institution', element: <InstitutionSettingsRoute /> },
              { path: 'institution/members', element: <InstitutionMembersRoute /> },
              { path: 'institution/roles', element: <InstitutionRolesRoute /> },
            ],
          },
          { element: <MessagingRoute />, children: [{ path: 'messages', element: <MessagesPage /> }] },
        ],
      },
    ],
  },
])
