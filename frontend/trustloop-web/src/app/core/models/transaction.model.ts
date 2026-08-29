/** Matches C# TransactionStatus */
export enum TransactionStatus {
  Pending = 0,
  Confirmed = 1,
  Completed = 2,
  Cancelled = 3,
}

export interface Transaction {
  id: string;
  productId: string;
  productTitle: string;
  productImage?: string | null;
  offerId: string;
  buyerId: string;
  buyerName: string;
  sellerId: string;
  sellerName: string;
  amount: number;
  status: TransactionStatus;
  createdAt: string;
  updatedAt: string;
  completedAt?: string | null;
}

export const TRANSACTION_STATUS_LABELS: Record<TransactionStatus, string> = {
  [TransactionStatus.Pending]: 'Pending',
  [TransactionStatus.Confirmed]: 'Confirmed',
  [TransactionStatus.Completed]: 'Completed',
  [TransactionStatus.Cancelled]: 'Cancelled',
};
