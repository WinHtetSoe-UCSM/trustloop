import { Component, EventEmitter, Input, Output } from '@angular/core';
import { DatePipe, NgClass } from '@angular/common';
import { Conversation } from '../../../core/models/conversation.model';
import { resolveMediaUrl } from '../../../core/utils/media-url';
import { LucideAngularModule } from 'lucide-angular';

@Component({
  selector: 'app-conversation-list',
  standalone: true,
  imports: [DatePipe, NgClass, LucideAngularModule],
  template: `
    <div class="divide-y divide-slate-100">
      @for (c of conversations; track c.id) {
        <button
          type="button"
          class="flex w-full gap-3 px-4 py-3 text-left transition hover:bg-slate-50"
          [ngClass]="c.id === selectedId ? 'bg-primary/5' : ''"
          (click)="select.emit(c)"
        >
          <div class="h-12 w-12 shrink-0 overflow-hidden rounded-xl bg-slate-100">
            @if (media(c.productImage)) {
              <img [src]="media(c.productImage)" [alt]="c.productTitle" class="h-full w-full object-cover" />
            } @else {
              <div class="flex h-full items-center justify-center text-slate-300">
                <lucide-icon name="image" [size]="18" />
              </div>
            }
          </div>
          <div class="min-w-0 flex-1">
            <div class="flex items-start justify-between gap-2">
              <p class="truncate font-medium text-charcoal">{{ c.productTitle }}</p>
              @if (c.unreadCount > 0) {
                <span
                  class="inline-flex h-5 min-w-5 items-center justify-center rounded-full bg-accent px-1.5 text-xs font-bold text-white"
                >
                  {{ c.unreadCount > 9 ? '9+' : c.unreadCount }}
                </span>
              }
            </div>
            <p class="truncate text-sm text-slate-500">
              {{ counterpartName(c) }} · {{ c.lastMessagePreview || 'No messages yet' }}
            </p>
            <p class="mt-0.5 text-xs text-slate-400">{{ c.lastMessageAt | date: 'short' }}</p>
          </div>
        </button>
      } @empty {
        <p class="px-4 py-8 text-center text-sm text-slate-500">No conversations yet.</p>
      }
    </div>
  `,
})
export class ConversationListComponent {
  @Input() conversations: Conversation[] = [];
  @Input() selectedId: string | null = null;
  @Input() currentUserId = '';

  @Output() select = new EventEmitter<Conversation>();

  media(url: string | null | undefined): string {
    return resolveMediaUrl(url);
  }

  counterpartName(c: Conversation): string {
    return c.buyerId === this.currentUserId ? c.sellerName : c.buyerName;
  }
}
