import { apiClient } from '../../../lib/apiClient';

export interface TutorConversationListItem {
  id: string;
  title: string;
  topic: string;
  courseId?: string | null;
  practiceLabId?: string | null;
  messageCount: number;
  lastMessageAtUtc: string;
  createdAtUtc: string;
}

export interface TutorMessage {
  id: string;
  role: 'user' | 'assistant' | string;
  content: string;
  modelUsed: string;
  sentAtUtc: string;
}

export interface TutorConversationDetail {
  id: string;
  title: string;
  topic: string;
  courseId?: string | null;
  practiceLabId?: string | null;
  lastMessageAtUtc: string;
  messages: TutorMessage[];
}

export interface SendTutorMessageResponse {
  conversationId: string;
  userMessage: TutorMessage;
  assistantMessage: TutorMessage;
}

export async function fetchTutorConversations(): Promise<TutorConversationListItem[]> {
  const { data } = await apiClient.get<TutorConversationListItem[]>('/v1/tutor/conversations');
  return data;
}

export async function fetchTutorConversation(conversationId: string): Promise<TutorConversationDetail> {
  const { data } = await apiClient.get<TutorConversationDetail>(
    `/v1/tutor/conversations/${conversationId}`,
  );
  return data;
}

export async function createTutorConversation(payload: {
  title?: string;
  topic: string;
  initialPrompt?: string;
}): Promise<TutorConversationDetail> {
  const { data } = await apiClient.post<TutorConversationDetail>('/v1/tutor/conversations', payload);
  return data;
}

export async function sendTutorMessage(
  conversationId: string,
  content: string,
): Promise<SendTutorMessageResponse> {
  const { data } = await apiClient.post<SendTutorMessageResponse>(
    `/v1/tutor/conversations/${conversationId}/messages`,
    { content },
  );
  return data;
}

export async function deleteTutorConversation(conversationId: string): Promise<void> {
  await apiClient.delete(`/v1/tutor/conversations/${conversationId}`);
}
