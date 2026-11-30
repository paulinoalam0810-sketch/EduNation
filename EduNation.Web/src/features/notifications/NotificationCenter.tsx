import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Bell, CheckCheck, ChevronRight, X } from 'lucide-react'
import { useNavigate } from 'react-router-dom'
import { useActiveInstitutionId, useAuth } from '../../app/auth-context'
import {
  getMyNotifications,
  getUnreadNotificationCount,
  markAllNotificationsRead,
  markNotificationRead,
  type InstitutionNotification,
} from './notifications-api'

const dateFormatter = new Intl.DateTimeFormat('es-DO', {
  dateStyle: 'short',
  timeStyle: 'short',
})

export function NotificationCenter() {
  const [open, setOpen] = useState(false)
  const { user } = useAuth()
  const institutionId = useActiveInstitutionId()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const enabled = Boolean(user?.id && institutionId)
  const queryKey = ['institution-notifications', institutionId, user?.id]
  const unreadKey = ['institution-notification-count', institutionId, user?.id]

  const notificationsQuery = useQuery({
    queryKey,
    queryFn: () => getMyNotifications(20, false),
    enabled: enabled && open,
    staleTime: 15_000,
    refetchInterval: open ? 60_000 : false,
  })

  const unreadQuery = useQuery({
    queryKey: unreadKey,
    queryFn: getUnreadNotificationCount,
    enabled,
    staleTime: 15_000,
    refetchInterval: 60_000,
  })

  const refreshNotifications = () => Promise.all([
    queryClient.invalidateQueries({ queryKey }),
    queryClient.invalidateQueries({ queryKey: unreadKey }),
  ])

  const markReadMutation = useMutation({
    mutationFn: (notificationId: string) => markNotificationRead(notificationId),
    onSuccess: refreshNotifications,
  })

  const markAllMutation = useMutation({
    mutationFn: () => markAllNotificationsRead(),
    onSuccess: refreshNotifications,
  })

  const unreadCount = unreadQuery.data ?? 0
  const notifications = notificationsQuery.data ?? []

  async function openNotification(notification: InstitutionNotification) {
    if (!notification.isRead) {
      try {
        await markReadMutation.mutateAsync(notification.id)
      } catch {
        // Navigation remains available even if the read receipt cannot be saved.
      }
    }
    setOpen(false)
    navigate(notification.actionUrl || '/')
  }

  return (
    <div className="notification-wrap">
      <button
        type="button"
        className="icon-button notification-button"
        aria-label={unreadCount > 0 ? `Notificaciones, ${unreadCount} sin leer` : 'Notificaciones'}
        aria-expanded={open}
        aria-controls="notification-popover"
        onClick={() => setOpen(value => !value)}
        disabled={!enabled}
      >
        <Bell size={19} />
        {unreadCount > 0 && <span className="notification-count">{unreadCount > 99 ? '99+' : unreadCount}</span>}
      </button>

      {open && (
        <section className="notification-popover" id="notification-popover" aria-label="Centro de notificaciones">
          <header className="notification-header">
            <div>
              <strong>Notificaciones</strong>
              <span>{unreadCount === 0 ? 'Todo está al día' : `${unreadCount} sin leer`}</span>
            </div>
            <div className="notification-header-actions">
              {unreadCount > 0 && (
                <button
                  type="button"
                  className="notification-mark-all"
                  onClick={() => markAllMutation.mutate()}
                  disabled={markAllMutation.isPending}
                >
                  <CheckCheck size={14} />
                  Marcar todas
                </button>
              )}
              <button type="button" className="icon-button notification-close" aria-label="Cerrar notificaciones" onClick={() => setOpen(false)}>
                <X size={17} />
              </button>
            </div>
          </header>

          <div className="notification-list">
            {notificationsQuery.isLoading && <p className="notification-state">Cargando notificaciones…</p>}
            {notificationsQuery.isError && (
              <div className="notification-state">
                <p>No se pudieron cargar las notificaciones.</p>
                <button type="button" onClick={() => void notificationsQuery.refetch()}>Reintentar</button>
              </div>
            )}
            {!notificationsQuery.isLoading && !notificationsQuery.isError && notifications.length === 0 && (
              <p className="notification-state">No tienes notificaciones por ahora.</p>
            )}
            {notifications.map(notification => (
              <button
                type="button"
                key={notification.id}
                className={'notification-item ' + (notification.isRead ? '' : 'notification-item-unread')}
                onClick={() => void openNotification(notification)}
              >
                <span className={'notification-indicator ' + (notification.isRead ? 'notification-indicator-read' : '')} />
                <span className="notification-item-content">
                  <strong>{notification.title}</strong>
                  <span>{notification.message}</span>
                  <time dateTime={notification.createdAt}>{dateFormatter.format(new Date(notification.createdAt))}</time>
                </span>
                <ChevronRight size={16} className="notification-chevron" />
              </button>
            ))}
          </div>
          <footer className="notification-footer">
            <span>Las notificaciones se actualizan automáticamente.</span>
          </footer>
        </section>
      )}
    </div>
  )
}
