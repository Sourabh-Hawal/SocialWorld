import { apiClient } from "../../api/client";

export interface ConversationParticipant {
  userId: string;
  username: string;
  displayName: string;
  avatarUrl?: string | null;
}

/** The server keeps a conversation extensible for future groups. The UI currently renders the other member. */
export interface Conversation {
  id: string;
  conversationId?: string;
  otherParticipant?: ConversationParticipant | null;
  participant?: ConversationParticipant | null;
  participants?: ConversationParticipant[];
  lastMessage?: Message | null;
  unreadCount: number;
  updatedAtUtc: string;
  createdAtUtc?: string;
}

export interface Message {
  id: string;
  conversationId: string;
  senderId: string;
  senderUsername?: string;
  senderDisplayName?: string;
  sender?: ConversationParticipant | null;
  body: string;
  clientMessageId?: string | null;
  createdAtUtc: string;
  deletedAtUtc?: string | null;
  isRead?: boolean;
}

export interface ConversationPage {
  items: Conversation[];
  nextCursor: string | null;
  hasMore: boolean;
}

export interface MessagePage {
  items: Message[];
  nextCursor: string | null;
  hasMore: boolean;
}

function pageParams(cursor: string | null, limit = 20) {
  return cursor ? { limit, cursor } : { limit };
}

export async function getConversations(cursor: string | null, signal?: AbortSignal) {
  const response = await apiClient.get<ConversationPage>("/conversations", {
    params: pageParams(cursor),
    signal,
  });
  return response.data;
}

export async function createConversation(userId: string) {
  const response = await apiClient.post<Conversation>("/conversations", { userId });
  return response.data;
}

export async function getMessages(conversationId: string, cursor: string | null, signal?: AbortSignal) {
  const response = await apiClient.get<MessagePage>(
    `/conversations/${encodeURIComponent(conversationId)}/messages`,
    { params: pageParams(cursor), signal },
  );
  return response.data;
}

export async function sendMessage(conversationId: string, body: string, clientMessageId: string) {
  const response = await apiClient.post<Message>(
    `/conversations/${encodeURIComponent(conversationId)}/messages`,
    { body, clientMessageId },
  );
  return response.data;
}

export async function markMessageRead(messageId: string) {
  await apiClient.put(`/messages/${encodeURIComponent(messageId)}/read`);
}

export function conversationId(conversation: Conversation) {
  return conversation.conversationId ?? conversation.id;
}

export function otherParticipant(conversation: Conversation, viewerId: string): ConversationParticipant | null {
  if (conversation.otherParticipant) return conversation.otherParticipant;
  if (conversation.participant) return conversation.participant;
  return conversation.participants?.find((participant) => participant.userId !== viewerId) ?? conversation.participants?.[0] ?? null;
}

