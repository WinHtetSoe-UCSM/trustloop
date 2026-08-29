import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { API_PATHS } from '../constants/api.constants';
import { ApiResponse } from '../models/api-response.model';
import { PaginatedResponse } from '../models/paginated-response.model';
import { Transaction } from '../models/transaction.model';

@Injectable({ providedIn: 'root' })
export class TransactionService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  list(page = 1, pageSize = 20): Observable<PaginatedResponse<Transaction>> {
    return this.http
      .get<ApiResponse<PaginatedResponse<Transaction>>>(
        `${this.baseUrl}${API_PATHS.transactions.mine}`,
        { params: this.pageParams(page, pageSize) }
      )
      .pipe(map((res) => this.unwrap(res)));
  }

  getById(id: string): Observable<Transaction> {
    return this.http
      .get<ApiResponse<Transaction>>(`${this.baseUrl}${API_PATHS.transactions.byId(id)}`)
      .pipe(map((res) => this.unwrap(res)));
  }

  confirm(id: string): Observable<Transaction> {
    return this.http
      .post<ApiResponse<Transaction>>(`${this.baseUrl}${API_PATHS.transactions.confirm(id)}`, {})
      .pipe(map((res) => this.unwrap(res)));
  }

  complete(id: string): Observable<Transaction> {
    return this.http
      .post<ApiResponse<Transaction>>(`${this.baseUrl}${API_PATHS.transactions.complete(id)}`, {})
      .pipe(map((res) => this.unwrap(res)));
  }

  cancel(id: string): Observable<Transaction> {
    return this.http
      .post<ApiResponse<Transaction>>(`${this.baseUrl}${API_PATHS.transactions.cancel(id)}`, {})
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
