import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { API_PATHS } from '../constants/api.constants';
import { ApiResponse } from '../models/api-response.model';
import { PaginatedResponse } from '../models/paginated-response.model';
import { CreateReviewRequest, Review } from '../models/review.model';

@Injectable({ providedIn: 'root' })
export class ReviewService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  create(payload: CreateReviewRequest): Observable<Review> {
    return this.http
      .post<ApiResponse<Review>>(`${this.baseUrl}${API_PATHS.reviews.create}`, payload)
      .pipe(map((res) => this.unwrap(res)));
  }

  getForUser(userId: string, page = 1, pageSize = 20): Observable<PaginatedResponse<Review>> {
    return this.http
      .get<ApiResponse<PaginatedResponse<Review>>>(
        `${this.baseUrl}${API_PATHS.users.reviews(userId)}`,
        { params: this.pageParams(page, pageSize) }
      )
      .pipe(map((res) => this.unwrap(res)));
  }

  getForProduct(productId: string, page = 1, pageSize = 20): Observable<PaginatedResponse<Review>> {
    return this.http
      .get<ApiResponse<PaginatedResponse<Review>>>(
        `${this.baseUrl}${API_PATHS.products.reviews(productId)}`,
        { params: this.pageParams(page, pageSize) }
      )
      .pipe(map((res) => this.unwrap(res)));
  }

  private pageParams(page: number, pageSize: number): HttpParams {
    return new HttpParams().set('page', String(page)).set('pageSize', String(pageSize));
  }

  private unwrap<T>(res: ApiResponse<T>): T {
    if (!res.success || res.data === null || res.data === undefined) {
      throw { error: res };
    }
    return res.data;
  }
}
