import { Review } from './review.model';
import { TrustScoreExplanation } from './trust-score.model';

export interface SellerProfile {
  id: string;
  name: string;
  profileImage?: string | null;
  bio?: string | null;
  location?: string | null;
  memberSince: string;
  isVerified: boolean;
  trustScore: number;
  averageRating: number;
  reviewCount: number;
  completedTransactionCount: number;
  responseRateEstimate: number;
  listingsCount: number;
  reviewsPreview: Review[];
  trustExplanation?: TrustScoreExplanation | null;
}

