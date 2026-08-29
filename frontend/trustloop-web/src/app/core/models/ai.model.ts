import { ProductListItem } from './product.model';
import { ProductCondition } from './product.model';

export interface AiChatHistoryItem {
  role: 'user' | 'assistant' | 'system';
  content: string;
}

export interface AiSearchFilters {
  searchText?: string | null;
  category?: string | null;
  categoryId?: string | null;
  maxPrice?: number | null;
  minPrice?: number | null;
  conditions: string[];
  location?: string | null;
  keywords: string[];
  brand?: string | null;
  model?: string | null;
}

export interface AiChatResponse {
  message: string;
  intent: string;
  filters?: AiSearchFilters | null;
  products: ProductListItem[];
  suggestedQuestions: string[];
  aiAvailable: boolean;
}

export interface ComparableListing {
  id: string;
  title: string;
  price: number;
  condition: string;
  location?: string | null;
  status: string;
}

export interface AiPriceEstimateRequest {
  categoryId?: string | null;
  category?: string | null;
  brand?: string | null;
  model?: string | null;
  condition?: ProductCondition | null;
  age?: string | null;
  usage?: string | null;
  storage?: string | null;
  ram?: string | null;
  location?: string | null;
  notes?: string | null;
}

export interface AiPriceEstimateResponse {
  minPrice?: number | null;
  maxPrice?: number | null;
  suggestedPrice?: number | null;
  confidence: string;
  reasoning: string[];
  comparables: ComparableListing[];
  insufficientData: boolean;
  message?: string | null;
  aiAvailable: boolean;
}

export interface AiListingAssistantRequest {
  categoryId?: string | null;
  category?: string | null;
  brand?: string | null;
  model?: string | null;
  condition?: ProductCondition | null;
  rawDescription: string;
  price?: number | null;
  location?: string | null;
  title?: string | null;
}

export interface AiListingAssistantResponse {
  suggestedTitle: string;
  suggestedDescription: string;
  suggestedHighlights: string[];
  missingInformation: string[];
  aiAvailable: boolean;
  message?: string | null;
}

export interface AiListingAnalyzerRequest {
  title?: string | null;
  description?: string | null;
  price?: number | null;
  condition?: ProductCondition | null;
  brand?: string | null;
  model?: string | null;
  location?: string | null;
  categoryId?: string | null;
  imageCount: number;
}

export interface AiListingAnalyzerResponse {
  score: number;
  good: string[];
  missing: string[];
  suggestions: string[];
  aiAvailable: boolean;
  message?: string | null;
}

export interface AiRiskAnalysisResponse {
  riskLevel: 'Low' | 'Medium' | 'High' | string;
  score: number;
  indicators: string[];
  recommendations: string[];
  questionsToAsk: string[];
  priceInsight?: string | null;
  safetyInsight?: string | null;
  comparables: ComparableListing[];
  aiAvailable: boolean;
  message?: string | null;
  whyAmISeeingThis: string;
}

export interface RecommendedProduct {
  product: ProductListItem;
  reason?: string | null;
  score: number;
}

export interface AiRecommendationResponse {
  items: RecommendedProduct[];
  summary?: string | null;
  coldStart: boolean;
  aiAvailable: boolean;
}

export interface AiSearchIntentResponse {
  filters: AiSearchFilters;
  products: ProductListItem[];
  explanation?: string | null;
  aiAvailable: boolean;
}
