import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { AuthContext, type AuthContextValue } from '../../app/auth-context'
import { testAuthValue } from '../../test-auth-value'
import { fireEvent, render, screen, waitFor } from '@testing-library/react'
import { MemoryRouter } from 'react-router-dom'
import { beforeEach, describe, expect, it, vi } from 'vitest'
import { apiRequest } from '../../services/api'
import { DocumentsPage } from './DocumentsPage'

vi.mock('../../services/api', () => ({
  apiRequest: vi.fn(),
  apiDownload: vi.fn(),
}))

const apiRequestMock = vi.mocked(apiRequest)

function renderDocumentsPage(authValue: AuthContextValue = testAuthValue, initialPath = '/documents') {
  const client = new QueryClient({ defaultOptions: { queries: { retry: false }, mutations: { retry: false } } })
  return render(
    <AuthContext.Provider value={authValue}>
      <QueryClientProvider client={client}>
        <MemoryRouter initialEntries={[initialPath]}><DocumentsPage /></MemoryRouter>
      </QueryClientProvider>
    </AuthContext.Provider>,
  )
}

const sampleDocument = {
  id: 'document-1',
  studentId: 'student-1',
  teacherId: null,
  category: 'Identidad',
  fileName: 'identidad.pdf',
  contentType: 'application/pdf',
  length: 1024,
  createdAt: '2026-11-30T12:00:00Z',
  uploadedByUserId: 'admin-1',
}

describe('DocumentsPage', () => {
  beforeEach(() => {
    vi.clearAllMocks()
    apiRequestMock.mockResolvedValue([sampleDocument])
  })

  it('loads documents for the selected student expediente', async () => {
    renderDocumentsPage(testAuthValue, '/documents?studentId=student-1')
    expect(await screen.findByText('identidad.pdf')).toBeInTheDocument()
    expect(apiRequestMock).toHaveBeenCalledWith('/documents?studentId=student-1')
  })

  it('shows only self-service documents to student accounts', async () => {
    const studentAuth = {
      ...testAuthValue,
      user: { ...testAuthValue.user!, roles: ['Student'], institutionRole: 'Student' },
    }
    renderDocumentsPage(studentAuth, '/documents')
    expect(await screen.findByText('identidad.pdf')).toBeInTheDocument()
    expect(apiRequestMock).toHaveBeenCalledWith('/documents/mine')
    expect(screen.queryByRole('heading', { name: 'Agregar documento' })).not.toBeInTheDocument()
  })

  it('uploads a selected file as multipart form data', async () => {
    apiRequestMock.mockResolvedValueOnce([sampleDocument]).mockResolvedValueOnce(sampleDocument)
    renderDocumentsPage()
    await screen.findByText('identidad.pdf')
    const file = new File(['%PDF-1.7'], 'certificado.pdf', { type: 'application/pdf' })
    fireEvent.change(screen.getByLabelText('Archivo'), { target: { files: [file] } })
    fireEvent.click(screen.getByRole('button', { name: 'Cargar documento' }))
    await waitFor(() => expect(apiRequestMock).toHaveBeenCalledWith('/documents', expect.objectContaining({
      method: 'POST',
      body: expect.any(FormData),
    })))
  })
})
