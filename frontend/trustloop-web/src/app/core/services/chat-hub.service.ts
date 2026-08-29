import { Injectable, OnDestroy, inject } from '@angular/core';
import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr';
import { Subject, Subscription, interval } from 'rxjs';
import { environment } from '../../../environments/environment';
import { AuthService } from './auth.service';
import { ConversationService } from './conversation.service';
import { Message } from '../models/message.model';

@Injectable({ providedIn: 'root' })
export class ChatHubService implements OnDestroy {
  private readonly auth = inject(AuthService);
  private readonly conversations = inject(ConversationService);

  private connection: HubConnection | null = null;
  private activeConversationId: string | null = null;
  private pollSub: Subscription | null = null;
  private usingPolling = false;

  private readonly messageSubject = new Subject<Message>();
  readonly messages$ = this.messageSubject.asObservable();

  async connect(conversationId: string): Promise<void> {
    await this.disconnect();
    this.activeConversationId = conversationId;

    const token = this.auth.token();
    if (!token) {
      this.startPolling(conversationId);
      return;
    }

    try {
      this.connection = new HubConnectionBuilder()
        .withUrl(environment.hubUrl, {
          accessTokenFactory: () => this.auth.token() ?? '',
        })
        .withAutomaticReconnect()
        .configureLogging(LogLevel.Warning)
        .build();

      this.connection.on('ReceiveMessage', (msg: Message) => {
        if (msg?.conversationId === this.activeConversationId) {
          this.messageSubject.next(msg);
        }
      });

      await this.connection.start();
      await this.connection.invoke('JoinConversation', conversationId);
      this.usingPolling = false;
    } catch {
      await this.stopHubQuietly();
      this.startPolling(conversationId);
    }
  }

  async disconnect(): Promise<void> {
    this.stopPolling();
    if (this.connection && this.activeConversationId) {
      try {
        if (this.connection.state === HubConnectionState.Connected) {
          await this.connection.invoke('LeaveConversation', this.activeConversationId);
        }
      } catch {
        /* ignore */
      }
    }
    await this.stopHubQuietly();
    this.activeConversationId = null;
    this.usingPolling = false;
  }

  async sendViaHub(conversationId: string, messageText: string): Promise<boolean> {
    if (
      !this.connection ||
      this.usingPolling ||
      this.connection.state !== HubConnectionState.Connected
    ) {
      return false;
    }
    try {
      await this.connection.invoke('SendMessage', conversationId, messageText);
      return true;
    } catch {
      return false;
    }
  }

  ngOnDestroy(): void {
    void this.disconnect();
    this.messageSubject.complete();
  }

  private startPolling(conversationId: string): void {
    this.usingPolling = true;
    let knownIds = new Set<string>();

    this.conversations.getMessages(conversationId, 1, 50).subscribe({
      next: (res) => {
        knownIds = new Set(res.items.map((m) => m.id));
      },
    });

    this.pollSub = interval(5000).subscribe(() => {
      this.conversations.getMessages(conversationId, 1, 50).subscribe({
        next: (res) => {
          const sorted = [...res.items].sort(
            (a, b) => new Date(a.createdAt).getTime() - new Date(b.createdAt).getTime()
          );
          for (const msg of sorted) {
            if (!knownIds.has(msg.id)) {
              knownIds.add(msg.id);
              this.messageSubject.next(msg);
            }
          }
        },
      });
    });
  }

  private stopPolling(): void {
    this.pollSub?.unsubscribe();
    this.pollSub = null;
  }

  private async stopHubQuietly(): Promise<void> {
    if (!this.connection) {
      return;
    }
    try {
      this.connection.off('ReceiveMessage');
      await this.connection.stop();
    } catch {
      /* ignore */
    }
    this.connection = null;
  }
}
