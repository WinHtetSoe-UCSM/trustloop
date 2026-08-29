/** Matches C# ReportReason */
export enum ReportReason {
  SuspiciousListing = 0,
  Fraud = 1,
  WrongInformation = 2,
  InappropriateContent = 3,
  Harassment = 4,
  Other = 5,
}

/** Matches C# ReportStatus */
export enum ReportStatus {
  Pending = 0,
  Reviewing = 1,
  Resolved = 2,
  Dismissed = 3,
}

export interface Report {
  id: string;
  reporterId: string;
  productId?: string | null;
  reportedUserId?: string | null;
  reason: ReportReason;
  description?: string | null;
  status: ReportStatus;
  createdAt: string;
  resolvedAt?: string | null;
}

export interface CreateReportRequest {
  productId?: string | null;
  reportedUserId?: string | null;
  reason: ReportReason;
  description?: string | null;
}

export const REPORT_REASON_LABELS: Record<ReportReason, string> = {
  [ReportReason.SuspiciousListing]: 'Suspicious listing',
  [ReportReason.Fraud]: 'Fraud',
  [ReportReason.WrongInformation]: 'Wrong information',
  [ReportReason.InappropriateContent]: 'Inappropriate content',
  [ReportReason.Harassment]: 'Harassment',
  [ReportReason.Other]: 'Other',
};
