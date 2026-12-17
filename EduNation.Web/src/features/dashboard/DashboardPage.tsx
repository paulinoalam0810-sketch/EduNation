import { useMemo } from 'react'
import { useQuery } from '@tanstack/react-query'
import { useAuth } from '../../app/auth-context'
import { apiRequest } from '../../services/api'
import { AcademicPortalPage } from './AcademicPortalPage'
import { DashboardOverview, type AcademicPeriod, type AcademicOverviewData, type AttendanceOverviewData } from './DashboardOverview'

export function DashboardPage() {
  const { user } = useAuth()
  const activeInstitutionId = user?.institutionId ?? ''
  const portalRole = user?.institutionRole ?? user?.roles.find(role => ['Student', 'Teacher', 'Guardian'].includes(role))
  const isPersonalPortal = portalRole === 'Student' || portalRole === 'Teacher' || portalRole === 'Guardian'

  const periodsQuery = useQuery({
    queryKey: ['dashboard', activeInstitutionId, 'academic-periods'],
    queryFn: () => apiRequest<AcademicPeriod[]>('/academic-periods'),
    enabled: !!user && !isPersonalPortal,
  })

  const activePeriod = useMemo(
    () => periodsQuery.data?.filter(period => period.isActive)
      .sort((left, right) => right.startDate.localeCompare(left.startDate))[0] ?? null,
    [periodsQuery.data],
  )

  const overviewQuery = useQuery({
    queryKey: ['dashboard', activeInstitutionId, 'overview', activePeriod?.id],
    queryFn: async () => {
      const [academic, attendance] = await Promise.all([
        apiRequest<AcademicOverviewData>(`/reports/academic-periods/${activePeriod!.id}/academic`),
        apiRequest<AttendanceOverviewData>(`/reports/academic-periods/${activePeriod!.id}/attendance`),
      ])
      return { academic, attendance }
    },
    enabled: !!activePeriod && !isPersonalPortal,
  })

  if (portalRole === 'Student' || portalRole === 'Teacher' || portalRole === 'Guardian') {
    return <AcademicPortalPage role={portalRole} />
  }

  return (
    <DashboardOverview
      activePeriod={activePeriod}
      periodsPending={periodsQuery.isPending}
      periodsError={periodsQuery.error}
      overview={overviewQuery.data}
      overviewPending={overviewQuery.isPending}
      overviewError={overviewQuery.error}
    />
  )
}
