import { Component, EventEmitter, Input, Output, inject, signal } from '@angular/core';
import { LucideAngularModule } from 'lucide-angular';
import { ButtonComponent } from '../../ui/button/button.component';
import { AiService } from '../../../core/services/ai.service';
import { AiListingAssistantResponse } from '../../../core/models/ai.model';
import { ProductCondition } from '../../../core/models/product.model';

@Component({
  selector: 'app-ai-listing-assistant',
  standalone: true,
  imports: [LucideAngularModule, ButtonComponent],
  template: `
    <div class="rounded-2xl border border-slate-200 bg-white p-4 shadow-card">
      <div class="flex items-start justify-between gap-3">
        <div>
          <h3 class="font-display text-lg font-semibold text-charcoal">AI Listing Assistant</h3>
          <p class="mt-1 text-sm text-slate-500">Improve your title and description without losing control.</p>
        </div>
        <app-button type="button" size="sm" [disabled]="loading() || !canGenerate" (click)="generate()">
          <lucide-icon name="sparkles" [size]="14" />
          Improve with AI
        </app-button>
      </div>

      @if (error()) {
        <p class="mt-3 text-sm text-amber-700">{{ error() }}</p>
      }

      @if (suggestion(); as s) {
        <div class="mt-4 space-y-3 rounded-xl bg-slate-50 p-4">
          <p class="text-xs font-semibold uppercase tracking-wide text-slate-500">AI Suggestion</p>
          <div>
            <p class="text-xs text-slate-500">Title</p>
            <p class="font-medium text-charcoal">{{ s.suggestedTitle }}</p>
          </div>
          <div>
            <p class="text-xs text-slate-500">Description</p>
            <p class="whitespace-pre-wrap text-sm text-slate-700">{{ s.suggestedDescription }}</p>
          </div>
          @if (s.suggestedHighlights.length) {
            <ul class="list-disc space-y-1 pl-5 text-sm text-slate-600">
              @for (h of s.suggestedHighlights; track h) {
                <li>{{ h }}</li>
              }
            </ul>
          }
          <div class="flex flex-wrap gap-2">
            <app-button type="button" size="sm" (click)="useSuggestion()">Use Suggestion</app-button>
            <app-button type="button" size="sm" variant="secondary" (click)="keepMine()">Keep Mine</app-button>
          </div>
        </div>
      }
    </div>
  `,
})
export class AiListingAssistantComponent {
  private readonly ai = inject(AiService);

  @Input() title = '';
  @Input() description = '';
  @Input() brand = '';
  @Input() model = '';
  @Input() location = '';
  @Input() categoryId = '';
  @Input() price: number | null = null;
  @Input() condition: ProductCondition | null = null;

  @Output() applySuggestion = new EventEmitter<{ title: string; description: string }>();

  loading = signal(false);
  error = signal<string | null>(null);
  suggestion = signal<AiListingAssistantResponse | null>(null);

  get canGenerate(): boolean {
    return (this.description?.trim().length ?? 0) >= 8 || (this.title?.trim().length ?? 0) >= 3;
  }

  generate(): void {
    this.loading.set(true);
    this.error.set(null);
    this.ai
      .generateListing({
        title: this.title,
        rawDescription: this.description || this.title,
        brand: this.brand || null,
        model: this.model || null,
        location: this.location || null,
        categoryId: this.categoryId || null,
        price: this.price,
        condition: this.condition,
      })
      .subscribe({
        next: (res) => {
          this.loading.set(false);
          if (!res.aiAvailable && !res.suggestedTitle) {
            this.error.set(res.message || 'AI assistance is temporarily unavailable.');
            return;
          }
          if (!res.aiAvailable && res.message) {
            this.error.set(res.message);
          }
          this.suggestion.set(res);
        },
        error: () => {
          this.loading.set(false);
          this.error.set('AI assistance is temporarily unavailable.');
        },
      });
  }

  useSuggestion(): void {
    const s = this.suggestion();
    if (!s) return;
    this.applySuggestion.emit({
      title: s.suggestedTitle,
      description: s.suggestedDescription,
    });
  }

  keepMine(): void {
    this.suggestion.set(null);
  }
}
