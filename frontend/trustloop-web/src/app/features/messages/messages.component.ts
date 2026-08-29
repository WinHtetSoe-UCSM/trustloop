import {
  Component,
  OnDestroy,
  OnInit,
  ViewChild,
  inject,
  signal,
} from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { Subscription } from 'rxjs';
import { ConversationListComponent } from '../../shared/components/conversation-list/conversation-list.component';
import { ChatWindowComponent } from '../../shared/components/chat-window/chat-window.component';
import { LoadingSpinnerComponent } from '../../shared/ui/loading-spinner/loading-spinner.component';
import { EmptyStateComponent } from '../../shared/ui/empty-state/empty-state.component';
import { AuthService } from '../../core/services/auth.service';
import { ConversationService } from '../../core/services/conversation.service';
import { ChatHubService } from '../../core/services/chat-hub.service';
import { ToastService } from '../../core/services/toast.service';
import { Conversation } from '../../core/models/conversation.model';
import { Message } from '../../core/models/message.model';

@Component({
  selector: 'app-messages',
  standalone: true,
  imports: [
    ConversationListComponent,
    ChatWindowComponent,
    LoadingSpinnerComponent,
    EmptyStateComponent,
  ],
  template: `
    <section class="tl-container py-6 md:py-8">
      <h1 class="font-display text-3xl font-bold text-charcoal">Messages</h1>
      <p class="mt-1 text-slate-500">Chat with buyers and sellers.</p>

      @if (listLoading()) {
        <app-loading-spinner class="mt-10 block" label="Loading conversations…" />
      } @else if (conversations().length === 0) {
        <app-empty-state
          class="mt-8 block"
          title="No conversations yet"
          description="Message a seller from a product page to start chatting."
        />
      } @else {
        <div
          class="mt-6 overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-card"
          style="height: min(70vh, 640px)"
        >
          <div class="flex h-full">
            <aside
              class="w-full border-r border-slate-100 md:w-80 md:shrink-0"
              [class.hidden]="mobileShowChat()"
              [class.md:block]="true"
            >
              <div class="h-full overflow-y-auto">
                <app-conversation-list
                  [conversations]="conversations()"
                  [selectedId]="selectedId()"
                  [currentUserId]="userId"
                  (select)="selectConversation($event)"
                />
              </div>
            </aside>

            <div
              class="min-w-0 flex-1"
              [class.hidden]="!mobileShowChat()"
              [class.md:block]="true"
            >
              <app-chat-window
                #chatWindow
                [conversation]="selected()"
                [messages]="messages()"
                [currentUserId]="userId"
                [loading]="messagesLoading()"
                [showBack]="true"
                (back)="mobileShowChat.set(false)"
                (send)="sendMessage($event)"
              />
            </div>
          </div>
        </div>
      }
    </section>
  `,
})
export class MessagesComponent implements OnInit, OnDestroy {
  @ViewChild('chatWindow') chatWindow?: ChatWindowComponent;

  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly auth = inject(AuthService);
  private readonly conversationsApi = inject(ConversationService);
  private readonly hub = inject(ChatHubService);
  private readonly toast = inject(ToastService);

  readonly conversations = signal<Conversation[]>([]);
  readonly selected = signal<Conversation | null>(null);
  readonly selectedId = signal<string | null>(null);
  readonly messages = signal<Message[]>([]);
  readonly listLoading = signal(true);
  readonly messagesLoading = signal(false);
  readonly mobileShowChat = signal(false);

  private hubSub?: Subscription;

  get userId(): string {
    return this.auth.currentUser()?.id ?? '';
  }

  ngOnInit(): void {
    this.loadConversations();

    this.hubSub = this.hub.messages$.subscribe((msg) => {
      if (msg.conversationId !== this.selectedId()) {
        return;
      }
      this.messages.update((list) => {
        if (list.some((m) => m.id === msg.id)) {
          return list;
        }
        return [...list, msg];
      });
      queueMicrotask(() => this.chatWindow?.scrollToBottom());
    });

    this.route.queryParamMap.subscribe((params) => {
      const id = params.get('id');
      if (id && id !== this.selectedId()) {
        this.openById(id);
      }
    });
  }

  ngOnDestroy(): void {
    this.hubSub?.unsubscribe();
    void this.hub.disconnect();
  }

  selectConversation(c: Conversation): void {
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: { id: c.id },
      queryParamsHandling: 'merge',
    });
    this.openConversation(c);
  }

  sendMessage(text: string): void {
    const c = this.selected();
    if (!c) {
      return;
    }

    void this.hub.sendViaHub(c.id, text).then((viaHub) => {
      if (viaHub) {
        this.chatWindow?.resetSending();
        return;
      }

      this.conversationsApi.sendMessage(c.id, { messageText: text }).subscribe({
        next: (msg) => {
          this.messages.update((list) =>
            list.some((m) => m.id === msg.id) ? list : [...list, msg]
          );
          this.chatWindow?.resetSending();
          queueMicrotask(() => this.chatWindow?.scrollToBottom());
          this.refreshListPreview(c.id, msg.messageText);
        },
        error: (err) => {
          this.chatWindow?.resetSending();
          this.toast.error(err?.error?.message ?? 'Could not send message.');
        },
      });
    });
  }

  private loadConversations(): void {
    this.listLoading.set(true);
    this.conversationsApi.list(1, 50).subscribe({
      next: (res) => {
        this.conversations.set(res.items);
        this.listLoading.set(false);
        const qid = this.route.snapshot.queryParamMap.get('id');
        if (qid) {
          this.openById(qid);
        }
      },
      error: () => {
        this.listLoading.set(false);
        this.toast.error('Could not load conversations.');
      },
    });
  }

  private openById(id: string): void {
    const existing = this.conversations().find((c) => c.id === id);
    if (existing) {
      this.openConversation(existing);
      return;
    }

    this.conversationsApi.getById(id).subscribe({
      next: (c) => {
        this.conversations.update((list) =>
          list.some((x) => x.id === c.id) ? list : [c, ...list]
        );
        this.openConversation(c);
      },
      error: () => this.toast.error('Conversation not found.'),
    });
  }

  private openConversation(c: Conversation): void {
    this.selected.set(c);
    this.selectedId.set(c.id);
    this.mobileShowChat.set(true);
    this.messagesLoading.set(true);
    this.messages.set([]);

    void this.hub.connect(c.id);

    this.conversationsApi.getMessages(c.id, 1, 50).subscribe({
      next: (res) => {
        const sorted = [...res.items].sort(
          (a, b) => new Date(a.createdAt).getTime() - new Date(b.createdAt).getTime()
        );
        this.messages.set(sorted);
        this.messagesLoading.set(false);
        queueMicrotask(() => this.chatWindow?.scrollToBottom());
      },
      error: () => {
        this.messagesLoading.set(false);
        this.toast.error('Could not load messages.');
      },
    });

    this.conversationsApi.markRead(c.id).subscribe({
      next: () => {
        this.conversations.update((list) =>
          list.map((item) => (item.id === c.id ? { ...item, unreadCount: 0 } : item))
        );
      },
    });
  }

  private refreshListPreview(conversationId: string, preview: string): void {
    this.conversations.update((list) =>
      list.map((c) =>
        c.id === conversationId
          ? {
              ...c,
              lastMessagePreview: preview,
              lastMessageAt: new Date().toISOString(),
            }
          : c
      )
    );
  }
}
