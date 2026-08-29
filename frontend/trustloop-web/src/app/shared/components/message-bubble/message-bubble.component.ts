import { Component, Input } from '@angular/core';
import { DatePipe, NgClass } from '@angular/common';
import { Message } from '../../../core/models/message.model';

@Component({
  selector: 'app-message-bubble',
  standalone: true,
  imports: [DatePipe, NgClass],
  template: `
    <div class="flex" [ngClass]="isMine ? 'justify-end' : 'justify-start'">
      <div
        class="max-w-xs rounded-2xl px-3.5 py-2 text-sm shadow-sm sm:max-w-md"
        [ngClass]="
          isMine
            ? 'bg-primary text-white rounded-br-md'
            : 'bg-white text-charcoal rounded-bl-md'
        "
      >
        @if (!isMine) {
          <p class="mb-0.5 text-xs font-medium text-primary">{{ message.senderName }}</p>
        }
        <p class="whitespace-pre-wrap break-words">{{ message.messageText }}</p>
        <p class="mt-1 text-xs" [ngClass]="isMine ? 'text-white/70' : 'text-slate-400'">
          {{ message.createdAt | date: 'shortTime' }}
        </p>
      </div>
    </div>
  `,
})
export class MessageBubbleComponent {
  @Input({ required: true }) message!: Message;
  @Input() isMine = false;
}
