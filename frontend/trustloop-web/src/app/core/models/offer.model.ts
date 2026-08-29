/** Matches C# OfferStatus */
export enum OfferStatus {
  Pending = 0,
  Accepted = 1,
  Rejected = 2,
  Countered = 3,
  Cancelled = 4,
  Expired = 5,
}

export interface Offer {
  id: string;
  productId: string;
  productTitle: string;
  productImage?: string | null;
  buyerId: string;
  buyerName: string;
  sellerId: string;
  sellerName: string;
  amount: number;
  message?: string | null;
  status: OfferStatus;
  createdAt: string;
  updatedAt: string;
  expiresAt?: string | null;
  parentOfferId?: string | null;
}

export interface CreateOfferRequest {
  productId: string;
  amount: number;
  message?: string | null;
}

export interface CounterOfferRequest {
  amount: number;
  message?: string | null;
}

export const OFFER_STATUS_LABELS: Record<OfferStatus, string> = {
  [OfferStatus.Pending]: 'Pending',
  [OfferStatus.Accepted]: 'Accepted',
  [OfferStatus.Rejected]: 'Rejected',
  [OfferStatus.Countered]: 'Countered',
  [OfferStatus.Cancelled]: 'Cancelled',
  [OfferStatus.Expired]: 'Expired',
};
