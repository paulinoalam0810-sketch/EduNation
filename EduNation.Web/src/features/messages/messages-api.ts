import { apiRequest } from '../../services/api'

export type MessageParticipant = { userId: string; email: string; joinedAt: string }
export type MessageItem = { id: string; senderUserId: string; senderEmail: string; body: string; sentAt: string }
export type ConversationSummary = { id: string; subject: string; createdByUserId: string; createdAt: string; lastMessageAt: string; unreadCount: number; participants: MessageParticipant[]; lastMessage: MessageItem | null }
export type ConversationDetail = { id: string; subject: string; createdAt: string; participants: MessageParticipant[]; messages: MessageItem[] }
export type MessagingRecipient = { userId: string; email: string; accountType: string }

export const getInbox = () => apiRequest<ConversationSummary[]>('/messages')
export const getConversation = (id: string) => apiRequest<ConversationDetail>('/messages/' + id)
export const getRecipients = (search = '') => apiRequest<MessagingRecipient[]>('/messages/recipients?search=' + encodeURIComponent(search))
export const createConversation = (input: { subject: string; body: string; participantUserIds: string[] }) =>
  apiRequest<ConversationSummary>('/messages', { method: 'POST', body: JSON.stringify(input) })
export const sendMessage = (id: string, body: string) =>
  apiRequest<MessageItem>('/messages/' + id + '/messages', { method: 'POST', body: JSON.stringify({ body }) })
export const markConversationRead = (id: string) =>
  apiRequest<void>('/messages/' + id + '/read', { method: 'POST' })
