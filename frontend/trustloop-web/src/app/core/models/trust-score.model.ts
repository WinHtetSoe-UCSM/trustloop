export interface TrustScoreFactor {
  key: string;
  label: string;
  score: number;
  weight: number;
  detail: string;
  positive: boolean;
}

export interface TrustScoreExplanation {
  score: number;
  summary: string;
  isNewSeller: boolean;
  factors: TrustScoreFactor[];
  disclaimer?: string;
}

export interface TrustScoreSummary {
  score: number;
  averageRating: number;
  reviewCount: number;
  completedTransactionCount: number;
  isVerified: boolean;
}
