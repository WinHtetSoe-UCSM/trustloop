import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { ApiResponse } from '../models/api-response.model';
import {
  AdminAiUsage,
  AdminDashboard,
  AdminProductItem,
  AdminReportItem,
  AdminUserItem,
  Paged,
} from '../models/admin.model';
import { API_PATHS } from '../constants/api.constants';

@Injectable({ providedIn: 'root' })
export class AdminService {
  private readonly http = inject(HttpClient);
  private readonly base = environment.apiBaseUrl;

  dashboard(): Observable<AdminDashboard> {
    return this.http
      .get<ApiResponse<AdminDashboard>>(`${this.base}${API_PATHS.admin.dashboard}`)
      .pipe(map((r) => this.unwrap(r)));
  }

  users(search = '', page = 1): Observable<Paged<AdminUserItem>> {
    let params = new HttpParams().set('page', page);
    if (search) params = params.set('search', search);
    return this.http
      .get<ApiResponse<Paged<AdminUserItem>>>(`${this.base}${API_PATHS.admin.users}`, { params })
      .pipe(map((r) => this.unwrap(r)));
  }

  user(id: string): Observable<AdminUserItem> {
    return this.http
      .get<ApiResponse<AdminUserItem>>(`${this.base}${API_PATHS.admin.user(id)}`)
      .pipe(map((r) => this.unwrap(r)));
  }

  suspend(id: string, reason?: string): Observable<unknown> {
    return this.http
      .post<ApiResponse<object>>(`${this.base}${API_PATHS.admin.suspend(id)}`, { reason })
      .pipe(map((r) => this.unwrap(r)));
  }

  unsuspend(id: string): Observable<unknown> {
    return this.http
      .post<ApiResponse<object>>(`${this.base}${API_PATHS.admin.unsuspend(id)}`, {})
      .pipe(map((r) => this.unwrap(r)));
  }

  products(search = '', status?: number, page = 1): Observable<Paged<AdminProductItem>> {
    let params = new HttpParams().set('page', page);
    if (search) params = params.set('search', search);
    if (status != null) params = params.set('status', status);
    return this.http
      .get<ApiResponse<Paged<AdminProductItem>>>(`${this.base}${API_PATHS.admin.products}`, { params })
      .pipe(map((r) => this.unwrap(r)));
  }

  moderateProduct(id: string, status: number, note?: string): Observable<unknown> {
    return this.http
      .post<ApiResponse<object>>(`${this.base}${API_PATHS.admin.moderateProduct(id)}`, { status, note })
      .pipe(map((r) => this.unwrap(r)));
  }

  reports(status?: number, page = 1): Observable<Paged<AdminReportItem>> {
    let params = new HttpParams().set('page', page);
    if (status != null) params = params.set('status', status);
    return this.http
      .get<ApiResponse<Paged<AdminReportItem>>>(`${this.base}${API_PATHS.admin.reports}`, { params })
      .pipe(map((r) => this.unwrap(r)));
  }

  moderateReport(id: string, status: number, resolutionNote?: string): Observable<AdminReportItem> {
    return this.http
      .post<ApiResponse<AdminReportItem>>(`${this.base}${API_PATHS.admin.moderateReport(id)}`, {
        status,
        resolutionNote,
      })
      .pipe(map((r) => this.unwrap(r)));
  }

  aiUsage(days = 7): Observable<AdminAiUsage> {
    return this.http
      .get<ApiResponse<AdminAiUsage>>(`${this.base}${API_PATHS.admin.aiUsage}`, {
        params: new HttpParams().set('days', days),
      })
      .pipe(map((r) => this.unwrap(r)));
  }

  private unwrap<T>(res: ApiResponse<T>): T {
    if (!res.success || res.data == null) throw { error: res };
    return res.data;
  }
}
