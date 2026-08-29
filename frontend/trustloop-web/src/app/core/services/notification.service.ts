import { Injectable, inject, signal } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map, tap } from 'rxjs';
import { environment } from '../../../environments/environment';
import { API_PATHS } from '../constants/api.constants';
import { ApiResponse } from '../models/api-response.model';
import { PaginatedResponse } from '../models/paginated-response.model';
import { AppNotification } from '../models/notification.model';

@Injectable({ providedIn: 'root' })
export class NotificationService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  readonly unreadCount = signal(0);

  list(
    page = 1,
    pageSize = 20,
    unreadOnly = false
  ): Observable<PaginatedResponse<AppNotification>> {
    let params = new HttpParams()
      .set('page', String(page))
      .set('pageSize', String(pageSize))
      .set('unreadOnly', String(unreadOnly));

    return this.http
      .get<ApiResponse<PaginatedResponse<AppNotification>>>(
        `${this.baseUrl}${API_PATHS.notifications.list}`,
        { params }
      )
      .pipe(map((res) => this.unwrap(res)));
  }

  refreshUnreadCount(): void {
    this.list(1, 1, true).subscribe({
      next: (res) => this.unreadCount.set(res.totalItems),
      error: () => this.unreadCount.set(0),
    });
  }

  markRead(id: string): Observable<void> {
    return this.http
      .post<ApiResponse<object>>(`${this.baseUrl}${API_PATHS.notifications.read(id)}`, {})
      .pipe(
        map((res) => {
          if (!res.success) {
            throw { error: res };
          }
        }),
        tap(() => this.refreshUnreadCount())
      );
  }

  markAllRead(): Observable<void> {
    return this.http
      .post<ApiResponse<object>>(`${this.baseUrl}${API_PATHS.notifications.readAll}`, {})
      .pipe(
        map((res) => {
          if (!res.success) {
            throw { error: res };
          }
        }),
        tap(() => this.unreadCount.set(0))
      );
  }

  private unwrap<T>(res: ApiResponse<T>): T {
    if (!res.success || res.data === null || res.data === undefined) {
      throw { error: res };
    }
    return res.data;
  }
}
