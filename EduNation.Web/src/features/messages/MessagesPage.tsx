import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Mail, MessageCircle, Plus, Send, Users } from 'lucide-react'
import { useAuth } from '../../app/auth-context'
import { createConversation, getConversation, getInbox, getRecipients, markConversationRead, sendMessage, type ConversationSummary } from './messages-api'

const dateTime = (value: string) => new Intl.DateTimeFormat('es-DO', { dateStyle: 'short', timeStyle: 'short' }).format(new Date(value))

export function MessagesPage() {
  const { user } = useAuth()
  const institutionId = user?.institutionId ?? ''
  const queryClient = useQueryClient()
  const [selectedId, setSelectedId] = useState('')
  const [composeOpen, setComposeOpen] = useState(false)
  const [subject, setSubject] = useState('')
  const [body, setBody] = useState('')
  const [recipientIds, setRecipientIds] = useState<string[]>([])
  const [recipientSearch, setRecipientSearch] = useState('')
  const [reply, setReply] = useState('')
  const [error, setError] = useState('')
  const inboxKey = ['messages', institutionId, user?.id]
  const inboxQuery = useQuery({ queryKey: inboxKey, queryFn: getInbox, enabled: !!institutionId })
  const detailQuery = useQuery({ queryKey: ['messages', institutionId, selectedId], queryFn: () => getConversation(selectedId), enabled: !!selectedId })
  const recipientsQuery = useQuery({ queryKey: ['message-recipients', institutionId, recipientSearch], queryFn: () => getRecipients(recipientSearch), enabled: composeOpen })
  const detail = detailQuery.data

  useEffect(() => {
    if (!selectedId || !detail) return
    void markConversationRead(selectedId).then(() => queryClient.invalidateQueries({ queryKey: ['messages', institutionId, user?.id] })).catch(() => undefined)
  }, [selectedId, detail, queryClient, institutionId, user?.id])

  const createMutation = useMutation({
    mutationFn: () => createConversation({ subject, body, participantUserIds: recipientIds }),
    onSuccess: async conversation => {
      setComposeOpen(false); setSubject(''); setBody(''); setRecipientIds([]); setError('')
      await queryClient.invalidateQueries({ queryKey: inboxKey })
      setSelectedId(conversation.id)
    },
    onError: cause => setError(cause instanceof Error ? cause.message : 'No se pudo crear la conversación.'),
  })
  const sendMutation = useMutation({
    mutationFn: () => sendMessage(selectedId, reply),
    onSuccess: async () => {
      setReply(''); setError('')
      await Promise.all([
        queryClient.invalidateQueries({ queryKey: ['messages', institutionId, selectedId] }),
        queryClient.invalidateQueries({ queryKey: inboxKey }),
      ])
    },
    onError: cause => setError(cause instanceof Error ? cause.message : 'No se pudo enviar el mensaje.'),
  })

  const conversations = inboxQuery.data ?? []
  const toggleRecipient = (id: string) => setRecipientIds(current => current.includes(id) ? current.filter(item => item !== id) : [...current, id])

  return <div className="students-page messages-page">
    <section className="students-heading"><div><p className="eyebrow">COMUNICACIÓN INSTITUCIONAL</p><h1>Mensajería</h1><p className="students-subtitle">Conversa con miembros activos de tu institución.</p></div><button className="primary-button" type="button" onClick={() => { setComposeOpen(value => !value); setError('') }}><Plus size={16} />Nuevo mensaje</button></section>
    {error && <p className="students-error" role="alert">{error}</p>}
    <div className="messages-layout">
      <aside className="messages-inbox">
        <div className="messages-panel-heading"><Mail size={17} /><strong>Bandeja de entrada</strong><span>{conversations.length}</span></div>
        {inboxQuery.isPending && <p className="students-state">Cargando conversaciones…</p>}
        {inboxQuery.isError && <p className="students-error">No se pudo cargar la bandeja.</p>}
        {!inboxQuery.isPending && conversations.length === 0 && <div className="messages-empty"><MessageCircle size={25} /><strong>Sin conversaciones</strong><span>Inicia una conversación con tu equipo.</span></div>}
        {conversations.map((conversation: ConversationSummary) => <button type="button" key={conversation.id} className={'messages-thread' + (selectedId === conversation.id ? ' active' : '')} onClick={() => { setSelectedId(conversation.id); setComposeOpen(false) }}>
          <span className="messages-thread-icon"><Users size={17} /></span><span className="messages-thread-copy"><strong>{conversation.subject}</strong><small>{conversation.lastMessage?.senderEmail ?? 'Conversación'} · {conversation.lastMessage?.body ?? ''}</small><time>{dateTime(conversation.lastMessageAt)}</time></span>
          {conversation.unreadCount > 0 && <span className="messages-unread">{conversation.unreadCount > 9 ? '9+' : conversation.unreadCount}</span>}
        </button>)}
      </aside>
      <section className="messages-conversation">
        {composeOpen ? <div className="messages-compose">
          <div className="messages-panel-heading"><Plus size={18} /><strong>Nueva conversación</strong></div>
          <label>Asunto<input maxLength={160} value={subject} onChange={event => setSubject(event.target.value)} placeholder="Asunto del mensaje" /></label>
          <label>Buscar destinatarios<input value={recipientSearch} onChange={event => setRecipientSearch(event.target.value)} placeholder="Correo electrónico" /></label>
          <div className="messages-recipient-list">{recipientsQuery.data?.map(item => <label key={item.userId} className="messages-recipient"><input type="checkbox" checked={recipientIds.includes(item.userId)} onChange={() => toggleRecipient(item.userId)} /><span><strong>{item.email}</strong><small>{item.accountType}</small></span></label>)}{recipientsQuery.isPending && <p className="students-state">Buscando miembros…</p>}{recipientsQuery.isError && <p className="students-error" role="alert">No se pudieron cargar los destinatarios. Intenta nuevamente.</p>}{!recipientsQuery.isPending && !recipientsQuery.isError && !recipientsQuery.data?.length && <p className="students-state">No hay destinatarios disponibles.</p>}</div>
          <label>Mensaje<textarea rows={5} maxLength={5000} value={body} onChange={event => setBody(event.target.value)} placeholder="Escribe tu mensaje…" /></label>
          <button className="primary-button" type="button" disabled={createMutation.isPending || !subject.trim() || !body.trim() || recipientIds.length === 0} onClick={() => createMutation.mutate()}><Send size={16} />Enviar mensaje</button>
        </div> : selectedId && detail ? <>
          <header className="messages-conversation-header"><div><h2>{detail.subject}</h2><p>{detail.participants.map(item => item.email).join(' · ')}</p></div><span>{detail.messages.length} mensajes</span></header>
          <div className="messages-history">{detail.messages.map(message => <article key={message.id} className={'messages-bubble' + (message.senderUserId === user?.id ? ' own' : '')}><div><strong>{message.senderUserId === user?.id ? 'Tú' : message.senderEmail}</strong><time>{dateTime(message.sentAt)}</time></div><p>{message.body}</p></article>)}{detail.messages.length === 0 && <p className="students-state">Todavía no hay mensajes.</p>}</div>
          <form className="messages-reply" onSubmit={event => { event.preventDefault(); sendMutation.mutate() }}><textarea rows={2} maxLength={5000} value={reply} onChange={event => setReply(event.target.value)} placeholder="Escribe una respuesta…" /><button className="primary-button" type="submit" disabled={sendMutation.isPending || !reply.trim()}><Send size={16} />Enviar</button></form>
        </> : <div className="messages-empty messages-empty-detail"><MessageCircle size={30} /><strong>Selecciona una conversación</strong><span>O crea un nuevo mensaje para comunicarte con tu institución.</span></div>}
      </section>
    </div>
  </div>
}
