export interface Message {
  id: string;
  conversationId: string;
  senderId: string;
  senderName: string;
  messageText: string;
  createdAt: string;
  isRead: boolean;
}

export interface SendMessageRequest {
  messageText: string;
}
