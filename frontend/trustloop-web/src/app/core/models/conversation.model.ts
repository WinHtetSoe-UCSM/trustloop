export interface Conversation {
  id: string;
  productId: string;
  productTitle: string;
  productImage?: string | null;
  buyerId: string;
  buyerName: string;
  sellerId: string;
  sellerName: string;
  createdAt: string;
  lastMessageAt: string;
  lastMessagePreview?: string | null;
  unreadCount: number;
}

export interface CreateConversationRequest {
  productId: string;
}
