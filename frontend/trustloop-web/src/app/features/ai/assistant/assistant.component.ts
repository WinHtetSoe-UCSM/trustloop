import { Component, ElementRef, OnInit, ViewChild, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import {
  AiMessageComponent,
  AiPromptSuggestionsComponent,
  AiUiMessage,
} from '../../../shared/components/ai-message/ai-message.component';
import { AiService } from '../../../core/services/ai.service';
import { AiChatHistoryItem } from '../../../core/models/ai.model';

const SUGGESTIONS = [
  'Find a laptop for university',
  'Is this price fair?',
  'Help me sell my phone',
  'Find something under 500,000 MMK',
  'What should I check before buying?',
  'Is this listing suspicious?',
  'ကျောင်းတက်ဖို့ programming လုပ်လို့ကောင်းတဲ့ laptop ၈ သိန်းအောက် ရှာပေးပါ',
];

@Component({
  selector: 'app-assistant',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    LucideAngularModule,
    ButtonComponent,
    AiMessageComponent,
    AiPromptSuggestionsComponent,
  ],
  template: `
    <section class="tl-container flex h-[calc(100vh-8rem)] flex-col py-4 md:py-8">
      <div class="mb-4 flex items-start justify-between gap-3">
        <div>
          <h1 class="font-display text-3xl font-bold text-charcoal">TrustLoop AI</h1>
          <p class="mt-1 text-slate-500">Your personal marketplace assistant</p>
        </div>
        <a routerLink="/ai/price-estimator" class="text-sm font-medium text-primary hover:underline">
          Price estimator
        </a>
      </div>

      <div
        class="flex min-h-0 flex-1 flex-col overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-card"
      >
        <div #scrollBox class="flex-1 space-y-4 overflow-y-auto p-4 md:p-6">
          @if (messages().length === 0) {
            <div class="space-y-4">
              <p class="text-sm text-slate-600">
                Ask in English, Burmese, or mixed language. I can search real TrustLoop listings.
              </p>
              <app-ai-prompt-suggestions [prompts]="suggestions" (selected)="send($event)" />
            </div>
          }
          @for (msg of messages(); track $index) {
            <app-ai-message [message]="msg" />
          }
          @if (loading()) {
            <p class="text-sm text-slate-500">TrustLoop AI is thinking…</p>
          }
        </div>

        <form class="flex gap-2 border-t border-slate-200 p-3 md:p-4" (ngSubmit)="send(draft)">
          <label class="sr-only" for="ai-input">Ask me anything</label>
          <input
            id="ai-input"
            name="draft"
            [(ngModel)]="draft"
            [disabled]="loading()"
            placeholder="Ask me anything..."
            class="flex-1 rounded-xl border border-slate-200 px-4 py-2.5 text-sm focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
          />
          <app-button type="submit" [disabled]="loading() || !draft.trim()">Send</app-button>
        </form>
      </div>
    </section>
  `,
})
export class AssistantComponent implements OnInit {
  private readonly ai = inject(AiService);
  private readonly route = inject(ActivatedRoute);

  @ViewChild('scrollBox') scrollBox?: ElementRef<HTMLDivElement>;

  readonly suggestions = SUGGESTIONS;
  readonly messages = signal<AiUiMessage[]>([]);
  readonly loading = signal(false);
  draft = '';
  productId: string | null = null;

  ngOnInit(): void {
    this.route.queryParamMap.subscribe((params) => {
      this.productId = params.get('productId');
      const prompt = params.get('prompt');
      if (prompt) {
        this.send(prompt);
      }
    });
  }

  send(text: string): void {
    const message = text.trim();
    if (!message || this.loading()) return;

    this.draft = '';
    this.messages.update((msgs) => [...msgs, { role: 'user', content: message }]);
    this.loading.set(true);
    this.scrollToBottom();

    const history: AiChatHistoryItem[] = this.messages()
      .slice(0, -1)
      .slice(-8)
      .map((m) => ({ role: m.role, content: m.content }));

    this.ai
      .chat(message, {
        productId: this.productId ?? undefined,
        history,
      })
      .subscribe({
        next: (res) => {
          this.loading.set(false);
          this.messages.update((msgs) => [
            ...msgs,
            {
              role: 'assistant',
              content: res.message,
              products: res.products,
            },
          ]);
          this.scrollToBottom();
        },
        error: () => {
          this.loading.set(false);
          this.messages.update((msgs) => [
            ...msgs,
            {
              role: 'assistant',
              content:
                'AI assistance is temporarily unavailable. You can still browse and search products normally.',
            },
          ]);
        },
      });
  }

  private scrollToBottom(): void {
    queueMicrotask(() => {
      const el = this.scrollBox?.nativeElement;
      if (el) el.scrollTop = el.scrollHeight;
    });
  }
}
