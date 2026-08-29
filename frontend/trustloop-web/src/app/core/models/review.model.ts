export interface Review {
  id: string;
  reviewerId: string;
  reviewerName: string;
  reviewerProfileImage?: string | null;
  reviewedUserId: string;
  reviewedUserName: string;
  productId: string;
  productTitle: string;
  transactionId: string;
  rating: number;
  comment?: string | null;
  createdAt: string;
}

export interface CreateReviewRequest {
  transactionId: string;
  rating: number;
  comment?: string | null;
}
