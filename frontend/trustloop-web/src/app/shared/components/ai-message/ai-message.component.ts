import { Component, EventEmitter, Input, Output } from '@angular/core';
import { ProductCardComponent } from '../product-card/product-card.component';
import { ProductListItem } from '../../../core/models/product.model';

export interface AiUiMessage {
  role: 'user' | 'assistant';
  content: string;
  products?: ProductListItem[];
}

@Component({
  selector: 'app-ai-message',
  standalone: true,
  imports: [ProductCardComponent],
  template: `
    <div class="flex" [class.justify-end]="message.role === 'user'">
      <div
        class="max-w-[90%] rounded-2xl px-4 py-3 text-sm leading-relaxed"
        [class.bg-primary]="message.role === 'user'"
        [class.text-white]="message.role === 'user'"
        [class.bg-slate-100]="message.role === 'assistant'"
        [class.text-charcoal]="message.role === 'assistant'"
      >
        <p class="whitespace-pre-wrap">{{ message.content }}</p>
        @if (message.products?.length) {
          <div class="mt-3 grid gap-3 sm:grid-cols-2">
            @for (p of message.products; track p.id) {
              <app-product-card [product]="p" />
            }
          </div>
        }
      </div>
    </div>
  `,
})
export class AiMessageComponent {
  @Input({ required: true }) message!: AiUiMessage;
}

@Component({
  selector: 'app-ai-prompt-suggestions',
  standalone: true,
  template: `
    <div class="flex flex-wrap gap-2">
      @for (prompt of prompts; track prompt) {
        <button
          type="button"
          class="rounded-full border border-slate-200 bg-white px-3 py-1.5 text-left text-xs font-medium text-slate-700 hover:border-primary hover:text-primary"
          (click)="selected.emit(prompt)"
        >
          {{ prompt }}
        </button>
      }
    </div>
  `,
})
export class AiPromptSuggestionsComponent {
  @Input() prompts: string[] = [];
  @Output() selected = new EventEmitter<string>();
}
