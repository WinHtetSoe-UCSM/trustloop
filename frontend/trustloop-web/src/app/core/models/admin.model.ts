export interface AdminDashboard {
  usersCount: number;
  suspendedUsersCount: number;
  productsCount: number;
  activeProductsCount: number;
  hiddenProductsCount: number;
  pendingReportsCount: number;
  transactionsCount: number;
  completedTransactionsCount: number;
  reviewsCount: number;
  offersCount: number;
  pendingOffersCount: number;
  aiRequestsLast24h: number;
  aiFailuresLast24h: number;
  pendingReports: AdminReportItem[];
  recentActivity: AdminActivityItem[];
}

export interface AdminActivityItem {
  type: string;
  summary: string;
  createdAt: string;
  referenceId?: string | null;
}

export interface AdminUserItem {
  id: string;
  name: string;
  email: string;
  trustScore: number;
  isVerified: boolean;
  isSuspended: boolean;
  createdAt: string;
  listingsCount: number;
  reportsAgainstCount: number;
  completedTransactionsCount: number;
  roles: string[];
  location?: string | null;
  bio?: string | null;
  suspendedAt?: string | null;
  suspendReason?: string | null;
  recentListings?: unknown[];
  recentReports?: AdminReportItem[];
}

export interface AdminProductItem {
  id: string;
  title: string;
  price: number;
  status: number;
  sellerId: string;
  sellerName: string;
  categoryName: string;
  location?: string | null;
  createdAt: string;
  reportCount: number;
}

export interface AdminReportItem {
  id: string;
  reporterId: string;
  reporterName: string;
  productId?: string | null;
  productTitle?: string | null;
  reportedUserId?: string | null;
  reportedUserName?: string | null;
  reason: number;
  description?: string | null;
  status: number;
  createdAt: string;
  resolvedAt?: string | null;
}

export interface AdminAiUsage {
  totalRequests: number;
  successCount: number;
  failureCount: number;
  averageDurationMs: number;
  totalTokens?: number | null;
  byFeature: { feature: string; count: number; failures: number; averageDurationMs: number }[];
}

export interface TrustScoreExplanation {
  score: number;
  summary: string;
  isNewSeller: boolean;
  factors: {
    key: string;
    label: string;
    score: number;
    weight: number;
    detail: string;
    positive: boolean;
  }[];
  disclaimer: string;
}

export interface Paged<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalItems: number;
  totalPages: number;
}
