/** Matches C# NotificationType */
export enum NotificationType {
  NewOffer = 0,
  OfferAccepted = 1,
  OfferRejected = 2,
  CounterOffer = 3,
  NewMessage = 4,
  TransactionUpdated = 5,
  NewReview = 6,
  ReportUpdated = 7,
}

export interface AppNotification {
  id: string;
  type: NotificationType;
  title: string;
  message: string;
  referenceId?: string | null;
  isRead: boolean;
  createdAt: string;
}
