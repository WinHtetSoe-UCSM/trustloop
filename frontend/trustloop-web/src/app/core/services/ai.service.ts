import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import {
  AiChatHistoryItem,
  AiChatResponse,
  AiListingAnalyzerRequest,
  AiListingAnalyzerResponse,
  AiListingAssistantRequest,
  AiListingAssistantResponse,
  AiPriceEstimateRequest,
  AiPriceEstimateResponse,
  AiRecommendationResponse,
  AiRiskAnalysisResponse,
  AiSearchIntentResponse,
} from '../models/ai.model';
import { API_PATHS } from '../constants/api.constants';

@Injectable({ providedIn: 'root' })
export class AiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  chat(
    message: string,
    options?: { productId?: string; history?: AiChatHistoryItem[] }
  ): Observable<AiChatResponse> {
    return this.http
      .post<ApiResponse<AiChatResponse>>(`${this.baseUrl}${API_PATHS.ai.chat}`, {
        message,
        productId: options?.productId ?? null,
        history: options?.history ?? [],
      })
      .pipe(map((res) => this.unwrap(res)));
  }

  estimatePrice(payload: AiPriceEstimateRequest): Observable<AiPriceEstimateResponse> {
    return this.http
      .post<ApiResponse<AiPriceEstimateResponse>>(
        `${this.baseUrl}${API_PATHS.ai.priceEstimate}`,
        payload
      )
      .pipe(map((res) => this.unwrap(res)));
  }

  generateListing(payload: AiListingAssistantRequest): Observable<AiListingAssistantResponse> {
    return this.http
      .post<ApiResponse<AiListingAssistantResponse>>(
        `${this.baseUrl}${API_PATHS.ai.listingAssistant}`,
        payload
      )
      .pipe(map((res) => this.unwrap(res)));
  }

  analyzeListing(payload: AiListingAnalyzerRequest): Observable<AiListingAnalyzerResponse> {
    return this.http
      .post<ApiResponse<AiListingAnalyzerResponse>>(
        `${this.baseUrl}${API_PATHS.ai.listingAnalyzer}`,
        payload
      )
      .pipe(map((res) => this.unwrap(res)));
  }

  analyzeRisk(payload: {
    productId?: string;
    title?: string;
    description?: string;
    price?: number;
  }): Observable<AiRiskAnalysisResponse> {
    return this.http
      .post<ApiResponse<AiRiskAnalysisResponse>>(`${this.baseUrl}${API_PATHS.ai.riskAnalysis}`, payload)
      .pipe(map((res) => this.unwrap(res)));
  }

  searchIntent(query: string): Observable<AiSearchIntentResponse> {
    return this.http
      .post<ApiResponse<AiSearchIntentResponse>>(`${this.baseUrl}${API_PATHS.ai.search}`, { query })
      .pipe(map((res) => this.unwrap(res)));
  }

  getRecommendations(categoryIds?: string[]): Observable<AiRecommendationResponse> {
    let params = new HttpParams();
    (categoryIds ?? []).forEach((id) => {
      params = params.append('categoryIds', id);
    });
    return this.http
      .get<ApiResponse<AiRecommendationResponse>>(`${this.baseUrl}${API_PATHS.ai.recommendations}`, {
        params,
      })
      .pipe(map((res) => this.unwrap(res)));
  }

  private unwrap<T>(res: ApiResponse<T>): T {
    if (!res.success || res.data == null) {
      throw { error: res };
    }
    return res.data;
  }
}
