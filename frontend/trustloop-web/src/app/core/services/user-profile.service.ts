import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { API_PATHS } from '../constants/api.constants';
import { ApiResponse } from '../models/api-response.model';
import { SellerProfile } from '../models/seller-profile.model';

@Injectable({ providedIn: 'root' })
export class UserProfileService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  getPublicProfile(userId: string): Observable<SellerProfile> {
    return this.http
      .get<ApiResponse<SellerProfile>>(`${this.baseUrl}${API_PATHS.users.profile(userId)}`)
      .pipe(map((res) => this.unwrap(res)));
  }

  private unwrap<T>(res: ApiResponse<T>): T {
    if (!res.success || res.data === null || res.data === undefined) {
      throw { error: res };
    }
    return res.data;
  }
}
