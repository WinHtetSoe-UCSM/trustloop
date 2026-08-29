import { Injectable, computed, inject, signal } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, tap, catchError, throwError, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { API_PATHS } from '../constants/api.constants';
import { AuthResponse, LoginRequest, RegisterRequest } from '../models/auth.model';
import { ApiResponse } from '../models/api-response.model';
import { User } from '../models/user.model';

const TOKEN_KEY = 'trustloop_token';

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  readonly currentUser = signal<User | null>(null);
  readonly token = signal<string | null>(this.readToken());

  readonly isAuthenticatedSignal = computed(() => !!this.token());

  constructor() {
    if (this.token()) {
      this.getCurrentUser().subscribe({ error: () => this.clearSession() });
    }
  }

  register(payload: RegisterRequest): Observable<AuthResponse> {
    return this.http
      .post<ApiResponse<AuthResponse>>(`${this.baseUrl}${API_PATHS.auth.register}`, payload)
      .pipe(
        map((res) => {
          if (!res.success || !res.data) {
            throw { error: res };
          }
          return res.data;
        }),
        tap((data) => this.setSession(data)),
        catchError((err) => throwError(() => err))
      );
  }

  login(payload: LoginRequest): Observable<AuthResponse> {
    return this.http
      .post<ApiResponse<AuthResponse>>(`${this.baseUrl}${API_PATHS.auth.login}`, payload)
      .pipe(
        map((res) => {
          if (!res.success || !res.data) {
            throw { error: res };
          }
          return res.data;
        }),
        tap((data) => this.setSession(data)),
        catchError((err) => throwError(() => err))
      );
  }

  logout(): void {
    this.clearSession();
  }

  getCurrentUser(): Observable<User> {
    return this.http.get<ApiResponse<User>>(`${this.baseUrl}${API_PATHS.auth.me}`).pipe(
      map((res) => {
        if (!res.success || !res.data) {
          throw { error: res };
        }
        return res.data;
      }),
      tap((user) => this.currentUser.set(user)),
      catchError((err) => throwError(() => err))
    );
  }

  isAuthenticated(): boolean {
    return !!this.token();
  }

  private setSession(data: AuthResponse): void {
    localStorage.setItem(TOKEN_KEY, data.token);
    this.token.set(data.token);
    this.currentUser.set(data.user);
  }

  private clearSession(): void {
    localStorage.removeItem(TOKEN_KEY);
    this.token.set(null);
    this.currentUser.set(null);
  }

  private readToken(): string | null {
    return localStorage.getItem(TOKEN_KEY);
  }
}
