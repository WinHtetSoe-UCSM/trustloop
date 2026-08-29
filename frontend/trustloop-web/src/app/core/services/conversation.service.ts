import { Injectable, inject } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable, map } from 'rxjs';
import { environment } from '../../../environments/environment';
import { API_PATHS } from '../constants/api.constants';
import { ApiResponse } from '../models/api-response.model';
import { PaginatedResponse } from '../models/paginated-response.model';
import { Conversation, CreateConversationRequest } from '../models/conversation.model';
import { Message, SendMessageRequest } from '../models/message.model';

@Injectable({ providedIn: 'root' })
export class ConversationService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = environment.apiBaseUrl;

  getOrCreate(payload: CreateConversationRequest): Observable<Conversation> {
    return this.http
      .post<ApiResponse<Conversation>>(`${this.baseUrl}${API_PATHS.conversations.list}`, payload)
      .pipe(map((res) => this.unwrap(res)));
  }

  list(page = 1, pageSize = 20): Observable<PaginatedResponse<Conversation>> {
    return this.http
      .get<ApiResponse<PaginatedResponse<Conversation>>>(
        `${this.baseUrl}${API_PATHS.conversations.list}`,
        { params: this.pageParams(page, pageSize) }
      )
      .pipe(map((res) => this.unwrap(res)));
  }

  getById(id: string): Observable<Conversation> {
    return this.http
      .get<ApiResponse<Conversation>>(`${this.baseUrl}${API_PATHS.conversations.byId(id)}`)
      .pipe(map((res) => this.unwrap(res)));
  }

  getMessages(
    conversationId: string,
    page = 1,
    pageSize = 50
  ): Observable<PaginatedResponse<Message>> {
    return this.http
      .get<ApiResponse<PaginatedResponse<Message>>>(
        `${this.baseUrl}${API_PATHS.conversations.messages(conversationId)}`,
        { params: this.pageParams(page, pageSize) }
      )
      .pipe(map((res) => this.unwrap(res)));
  }

  sendMessage(conversationId: string, payload: SendMessageRequest): Observable<Message> {
    return this.http
      .post<ApiResponse<Message>>(
        `${this.baseUrl}${API_PATHS.conversations.messages(conversationId)}`,
        payload
      )
      .pipe(map((res) => this.unwrap(res)));
  }

  markRead(conversationId: string): Observable<void> {
    return this.http
      .post<ApiResponse<object>>(
        `${this.baseUrl}${API_PATHS.conversations.read(conversationId)}`,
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
