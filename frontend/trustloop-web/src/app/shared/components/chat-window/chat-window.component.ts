import {
  Component,
  ElementRef,
  EventEmitter,
  Input,
  OnChanges,
  Output,
  ViewChild,
  signal,
} from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LucideAngularModule } from 'lucide-angular';
import { Conversation } from '../../../core/models/conversation.model';
import { Message } from '../../../core/models/message.model';
import { MessageBubbleComponent } from '../message-bubble/message-bubble.component';
import { LoadingSpinnerComponent } from '../../ui/loading-spinner/loading-spinner.component';
import { ButtonComponent } from '../../ui/button/button.component';
import { resolveMediaUrl } from '../../../core/utils/media-url';

@Component({
  selector: 'app-chat-window',
  standalone: true,
  imports: [
    FormsModule,
    LucideAngularModule,
    MessageBubbleComponent,
    LoadingSpinnerComponent,
    ButtonComponent,
  ],
  template: `
    <div class="flex h-full min-h-0 flex-col bg-surface">
      @if (conversation; as c) {
        <header class="flex items-center gap-3 border-b border-slate-200 bg-white px-4 py-3">
          @if (showBack) {
            <button
              type="button"
              class="rounded-lg p-1.5 text-slate-500 hover:bg-slate-100 md:hidden"
              aria-label="Back"
              (click)="back.emit()"
            >
              <lucide-icon name="chevron-left" [size]="20" />
            </button>
          }
          <div class="h-10 w-10 shrink-0 overflow-hidden rounded-xl bg-slate-100">
            @if (media(c.productImage)) {
              <img [src]="media(c.productImage)" [alt]="c.productTitle" class="h-full w-full object-cover" />
            }
          </div>
          <div class="min-w-0">
            <p class="truncate font-semibold text-charcoal">{{ c.productTitle }}</p>
            <p class="truncate text-sm text-slate-500">{{ counterpartName }}</p>
          </div>
        </header>

        <div #scrollBox class="flex-1 space-y-3 overflow-y-auto px-4 py-4">
          @if (loading) {
            <app-loading-spinner label="Loading messages…" />
          } @else {
            @for (msg of messages; track msg.id) {
              <app-message-bubble [message]="msg" [isMine]="msg.senderId === currentUserId" />
            } @empty {
              <p class="py-8 text-center text-sm text-slate-500">Say hello to start the chat.</p>
            }
          }
        </div>

        <form class="flex gap-2 border-t border-slate-200 bg-white p-3" (ngSubmit)="onSend()">
          <input
            type="text"
            [(ngModel)]="draft"
            name="draft"
            maxlength="2000"
            placeholder="Type a message…"
            class="flex-1 rounded-xl border border-slate-200 px-4 py-2.5 text-sm focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
            [disabled]="sending()"
          />
          <app-button type="submit" [disabled]="!canSend || sending()">
            {{ sending() ? '…' : 'Send' }}
          </app-button>
        </form>
      } @else {
        <div class="flex flex-1 items-center justify-center p-8 text-sm text-slate-500">
          Select a conversation to start chatting.
        </div>
      }
    </div>
  `,
})
export class ChatWindowComponent implements OnChanges {
  @ViewChild('scrollBox') scrollBox?: ElementRef<HTMLDivElement>;

  @Input() conversation: Conversation | null = null;
  @Input() messages: Message[] = [];
  @Input() currentUserId = '';
  @Input() loading = false;
  @Input() showBack = false;

  @Output() send = new EventEmitter<string>();
  @Output() back = new EventEmitter<void>();

  draft = '';
  readonly sending = signal(false);

  get counterpartName(): string {
    const c = this.conversation;
    if (!c) {
      return '';
    }
    return c.buyerId === this.currentUserId ? c.sellerName : c.buyerName;
  }

  get canSend(): boolean {
    return this.draft.trim().length > 0;
  }

  ngOnChanges(): void {
    this.sending.set(false);
    queueMicrotask(() => this.scrollToBottom());
  }

  media(url: string | null | undefined): string {
    return resolveMediaUrl(url);
  }

  onSend(): void {
    const text = this.draft.trim();
    if (!text || this.sending()) {
      return;
    }
    this.sending.set(true);
    this.send.emit(text);
    this.draft = '';
  }

  resetSending(): void {
    this.sending.set(false);
  }

  scrollToBottom(): void {
    const el = this.scrollBox?.nativeElement;
    if (el) {
      el.scrollTop = el.scrollHeight;
    }
  }
}
