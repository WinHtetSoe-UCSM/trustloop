import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { API_PATHS } from '../constants/api.constants';
import { ApiResponse } from '../models/api-response.model';
import { PaginatedResponse } from '../models/paginated-response.model';
import {
  CreateProductRequest,
  ProductDetail,
  ProductListItem,
  ProductQueryParams,
  UpdateProductRequest,
} from '../models/product.model';

@Injectable({ providedIn: 'root' })
export class ProductService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  getProducts(params: ProductQueryParams = {}): Observable<PaginatedResponse<ProductListItem>> {
    return this.http
      .get<ApiResponse<PaginatedResponse<ProductListItem>>>(
        `${this.baseUrl}${API_PATHS.products.list}`,
        { params: this.toHttpParams(params) }
      )
      .pipe(map((res) => this.unwrap(res)));
  }

  getProduct(id: string): Observable<ProductDetail> {
    return this.http
      .get<ApiResponse<ProductDetail>>(`${this.baseUrl}${API_PATHS.products.byId(id)}`)
      .pipe(map((res) => this.unwrap(res)));
  }

  createProduct(payload: CreateProductRequest): Observable<ProductDetail> {
    return this.http
      .post<ApiResponse<ProductDetail>>(`${this.baseUrl}${API_PATHS.products.list}`, payload)
      .pipe(map((res) => this.unwrap(res)));
  }

  updateProduct(id: string, payload: UpdateProductRequest): Observable<ProductDetail> {
    return this.http
      .put<ApiResponse<ProductDetail>>(`${this.baseUrl}${API_PATHS.products.byId(id)}`, payload)
      .pipe(map((res) => this.unwrap(res)));
  }

  deleteProduct(id: string): Observable<void> {
    return this.http
      .delete<ApiResponse<object>>(`${this.baseUrl}${API_PATHS.products.byId(id)}`)
      .pipe(
        map((res) => {
          if (!res.success) {
            throw { error: res };
          }
        })
      );
  }

  getMyListings(
    page = 1,
    pageSize = 20
  ): Observable<PaginatedResponse<ProductListItem>> {
    let params = new HttpParams().set('page', String(page)).set('pageSize', String(pageSize));
    return this.http
      .get<ApiResponse<PaginatedResponse<ProductListItem>>>(
        `${this.baseUrl}${API_PATHS.products.mine}`,
        { params }
      )
      .pipe(map((res) => this.unwrap(res)));
  }

  private toHttpParams(query: ProductQueryParams): HttpParams {
    let params = new HttpParams();
    const entries: [string, string | number | boolean | undefined][] = [
      ['search', query.search],
      ['categoryId', query.categoryId],
      ['location', query.location],
      ['minPrice', query.minPrice],
      ['maxPrice', query.maxPrice],
      ['condition', query.condition],
      ['sort', query.sort],
      ['page', query.page],
      ['pageSize', query.pageSize],
      ['sellerId', query.sellerId],
      ['includeInactive', query.includeInactive],
    ];

    for (const [key, value] of entries) {
      if (value !== undefined && value !== null && value !== '') {
        params = params.set(key, String(value));
      }
    }

    return params;
  }

  private unwrap<T>(res: ApiResponse<T>): T {
    if (!res.success || res.data === null || res.data === undefined) {
      throw { error: res };
    }
    return res.data;
  }
}
