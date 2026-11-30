import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter, useLocation } from 'react-router-dom'
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest'
import { TestAuthProvider } from '../../test-utils'
import { NotificationCenter } from './NotificationCenter'
import {
  getMyNotifications,
  getUnreadNotificationCount,
  markAllNotificationsRead,
  markNotificationRead,
} from './notifications-api'

vi.mock('./notifications-api', () => ({
  getMyNotifications: vi.fn(),
  getUnreadNotificationCount: vi.fn(),
  markAllNotificationsRead: vi.fn(),
  markNotificationRead: vi.fn(),
}))

function CurrentPath() {
  const location = useLocation()
  return <output data-testid="current-path">{location.pathname}</output>
}

function renderNotificationCenter() {
  const client = new QueryClient({
    defaultOptions: { queries: { retry: false }, mutations: { retry: false } },
  })
  return render(
    <TestAuthProvider>
      <QueryClientProvider client={client}>
        <MemoryRouter initialEntries={['/']}>
          <NotificationCenter />
          <CurrentPath />
        </MemoryRouter>
      </QueryClientProvider>
    </TestAuthProvider>,
  )
}

describe('NotificationCenter', () => {
  let unreadCount: number

  beforeEach(() => {
    vi.clearAllMocks()
    unreadCount = 2
    vi.mocked(getUnreadNotificationCount).mockImplementation(async () => unreadCount)
    vi.mocked(getMyNotifications).mockResolvedValue([{
      id: 'notification-1',
      type: 'GradePublished',
      title: 'Calificaciones publicadas',
      message: 'Ya están disponibles tus calificaciones.',
      actionUrl: '/academics',
      createdAt: '2026-11-29T18:00:00Z',
      readAt: null,
      isRead: false,
    }])
    vi.mocked(markNotificationRead).mockResolvedValue(undefined)
    vi.mocked(markAllNotificationsRead).mockImplementation(async () => {
      unreadCount = 0
      return { updatedCount: 2 }
    })
  })

  afterEach(() => vi.restoreAllMocks())

  it('shows unread notifications and marks one as read before navigating', async () => {
    renderNotificationCenter()

    fireEvent.click(await screen.findByRole('button', { name: 'Notificaciones, 2 sin leer' }))
    const notification = await screen.findByRole('button', { name: /Calificaciones publicadas/ })
    expect(screen.getByText('Ya están disponibles tus calificaciones.')).toBeInTheDocument()

    fireEvent.click(notification)

    await waitFor(() => expect(markNotificationRead).toHaveBeenCalledWith('notification-1'))
    expect(await screen.findByTestId('current-path')).toHaveTextContent('/academics')
  })

  it('marks all notifications as read and refreshes the unread count', async () => {
    renderNotificationCenter()

    fireEvent.click(await screen.findByRole('button', { name: 'Notificaciones, 2 sin leer' }))
    fireEvent.click(await screen.findByRole('button', { name: /Marcar todas/ }))

    await waitFor(() => expect(markAllNotificationsRead).toHaveBeenCalled())
    expect(await screen.findByText('Todo está al día')).toBeInTheDocument()
  })
})
