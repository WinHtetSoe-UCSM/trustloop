import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { API_PATHS } from '../constants/api.constants';
import { ApiResponse } from '../models/api-response.model';
import { PaginatedResponse } from '../models/paginated-response.model';
import { CounterOfferRequest, CreateOfferRequest, Offer } from '../models/offer.model';

@Injectable({ providedIn: 'root' })
export class OfferService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  create(payload: CreateOfferRequest): Observable<Offer> {
    return this.http
      .post<ApiResponse<Offer>>(`${this.baseUrl}${API_PATHS.offers.list}`, payload)
      .pipe(map((res) => this.unwrap(res)));
  }

  getMine(page = 1, pageSize = 20): Observable<PaginatedResponse<Offer>> {
    return this.http
      .get<ApiResponse<PaginatedResponse<Offer>>>(`${this.baseUrl}${API_PATHS.offers.mine}`, {
        params: this.pageParams(page, pageSize),
      })
      .pipe(map((res) => this.unwrap(res)));
  }

  getReceived(page = 1, pageSize = 20): Observable<PaginatedResponse<Offer>> {
    return this.http
      .get<ApiResponse<PaginatedResponse<Offer>>>(`${this.baseUrl}${API_PATHS.offers.received}`, {
        params: this.pageParams(page, pageSize),
      })
      .pipe(map((res) => this.unwrap(res)));
  }

  getById(id: string): Observable<Offer> {
    return this.http
      .get<ApiResponse<Offer>>(`${this.baseUrl}${API_PATHS.offers.byId(id)}`)
      .pipe(map((res) => this.unwrap(res)));
  }

  accept(id: string): Observable<Offer> {
    return this.http
      .post<ApiResponse<Offer>>(`${this.baseUrl}${API_PATHS.offers.accept(id)}`, {})
      .pipe(map((res) => this.unwrap(res)));
  }

  reject(id: string): Observable<Offer> {
    return this.http
      .post<ApiResponse<Offer>>(`${this.baseUrl}${API_PATHS.offers.reject(id)}`, {})
      .pipe(map((res) => this.unwrap(res)));
  }

  counter(id: string, payload: CounterOfferRequest): Observable<Offer> {
    return this.http
      .post<ApiResponse<Offer>>(`${this.baseUrl}${API_PATHS.offers.counter(id)}`, payload)
      .pipe(map((res) => this.unwrap(res)));
  }

  cancel(id: string): Observable<Offer> {
    return this.http
      .post<ApiResponse<Offer>>(`${this.baseUrl}${API_PATHS.offers.cancel(id)}`, {})
      .pipe(map((res) => this.unwrap(res)));
  }

  getProductHistory(productId: string): Observable<Offer[]> {
    return this.http
      .get<ApiResponse<Offer[]>>(`${this.baseUrl}${API_PATHS.products.offerHistory(productId)}`)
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
