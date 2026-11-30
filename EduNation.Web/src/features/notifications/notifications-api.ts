import { apiRequest } from '../../services/api'

export type InstitutionNotification = {
  id: string
  type: string
  title: string
  message: string
  actionUrl: string | null
  createdAt: string
  readAt: string | null
  isRead: boolean
}

export const getMyNotifications = (take = 20, unreadOnly = false) =>
  apiRequest<InstitutionNotification[]>(`/notifications?take=${take}&unreadOnly=${unreadOnly}`)

export const getUnreadNotificationCount = async () => {
  const result = await apiRequest<{ count: number }>('/notifications/unread-count')
  return result.count
}

export const markNotificationRead = (notificationId: string) =>
  apiRequest<void>(`/notifications/${notificationId}/read`, { method: 'POST' })

export const markAllNotificationsRead = () =>
  apiRequest<{ updatedCount: number }>('/notifications/read-all', { method: 'POST' })
