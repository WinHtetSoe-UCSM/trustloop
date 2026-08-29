import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { API_PATHS } from '../constants/api.constants';
import { ApiResponse } from '../models/api-response.model';
import { ProductImage } from '../models/product.model';

@Injectable({ providedIn: 'root' })
export class ImageUploadService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  uploadProductImage(productId: string, file: File): Observable<ProductImage> {
    const formData = new FormData();
    formData.append('file', file);

    return this.http
      .post<ApiResponse<ProductImage>>(
        `${this.baseUrl}${API_PATHS.products.images(productId)}`,
        formData
      )
      .pipe(map((res) => this.unwrap(res)));
  }

  deleteProductImage(productId: string, imageId: string): Observable<void> {
    return this.http
      .delete<ApiResponse<object>>(
        `${this.baseUrl}${API_PATHS.products.image(productId, imageId)}`
      )
      .pipe(
        map((res) => {
          if (!res.success) {
            throw { error: res };
          }
        })
      );
  }

  setPrimaryImage(productId: string, imageId: string): Observable<void> {
    return this.http
      .put<ApiResponse<object>>(
        `${this.baseUrl}${API_PATHS.products.setPrimary(productId, imageId)}`,
        {}
      )
      .pipe(
        map((res) => {
          if (!res.success) {
            throw { error: res };
          }
        })
      );
  }

  private unwrap<T>(res: ApiResponse<T>): T {
    if (!res.success || res.data === null || res.data === undefined) {
      throw { error: res };
    }
    return res.data;
  }
}
