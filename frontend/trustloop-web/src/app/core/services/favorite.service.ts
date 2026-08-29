import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { API_PATHS } from '../constants/api.constants';
import { ApiResponse } from '../models/api-response.model';
import { PaginatedResponse } from '../models/paginated-response.model';
import { ProductListItem } from '../models/product.model';
import { FavoriteStatus } from '../models/favorite.model';

@Injectable({ providedIn: 'root' })
export class FavoriteService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  getFavorites(
    page = 1,
    pageSize = 20
  ): Observable<PaginatedResponse<ProductListItem>> {
    const params = new HttpParams().set('page', String(page)).set('pageSize', String(pageSize));
    return this.http
      .get<ApiResponse<PaginatedResponse<ProductListItem>>>(
        `${this.baseUrl}${API_PATHS.favorites.list}`,
        { params }
      )
      .pipe(map((res) => this.unwrap(res)));
  }

  addFavorite(productId: string): Observable<void> {
    return this.http
      .post<ApiResponse<object>>(`${this.baseUrl}${API_PATHS.favorites.byProduct(productId)}`, {})
      .pipe(
        map((res) => {
          if (!res.success) {
            throw { error: res };
          }
        })
      );
  }

  removeFavorite(productId: string): Observable<void> {
    return this.http
      .delete<ApiResponse<object>>(`${this.baseUrl}${API_PATHS.favorites.byProduct(productId)}`)
      .pipe(
        map((res) => {
          if (!res.success) {
            throw { error: res };
          }
        })
      );
  }

  isFavorite(productId: string): Observable<boolean> {
    return this.http
      .get<ApiResponse<FavoriteStatus>>(
        `${this.baseUrl}${API_PATHS.favorites.status(productId)}`
      )
      .pipe(map((res) => this.unwrap(res).isFavorite));
  }

  private unwrap<T>(res: ApiResponse<T>): T {
    if (!res.success || res.data === null || res.data === undefined) {
      throw { error: res };
    }
    return res.data;
  }
}
