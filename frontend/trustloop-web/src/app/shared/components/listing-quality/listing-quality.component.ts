import { Component, EventEmitter, Input, Output, inject, signal } from '@angular/core';
import { ButtonComponent } from '../../ui/button/button.component';
import { AiService } from '../../../core/services/ai.service';
import { AiListingAnalyzerResponse } from '../../../core/models/ai.model';
import { ProductCondition } from '../../../core/models/product.model';

@Component({
  selector: 'app-listing-quality',
  standalone: true,
  imports: [ButtonComponent],
  template: `
    <div class="rounded-2xl border border-slate-200 bg-white p-4 shadow-card">
      <div class="flex items-center justify-between gap-3">
        <div>
          <h3 class="font-display text-lg font-semibold text-charcoal">Listing Quality</h3>
          <p class="text-sm text-slate-500">Advisory score — publishing is not blocked.</p>
        </div>
        <app-button type="button" size="sm" variant="secondary" [disabled]="loading()" (click)="analyze()">
          Analyze Listing
        </app-button>
      </div>

      @if (result(); as r) {
        <div class="mt-4">
          <div class="mb-2 flex items-center justify-between text-sm">
            <span class="font-medium text-charcoal">{{ r.score }}/100</span>
            <span class="text-slate-500">{{ r.score }}%</span>
          </div>
          <div class="h-2 overflow-hidden rounded-full bg-slate-100">
            <div class="h-full rounded-full bg-primary transition-all" [style.width.%]="r.score"></div>
          </div>

          @if (r.good.length) {
            <ul class="mt-4 space-y-1 text-sm text-slate-700">
              @for (g of r.good; track g) {
                <li>✓ {{ g }}</li>
              }
            </ul>
          }
          @if (r.missing.length) {
            <ul class="mt-3 space-y-1 text-sm text-amber-700">
              @for (m of r.missing; track m) {
                <li>⚠ {{ m }}</li>
              }
            </ul>
          }
          @if (r.suggestions.length) {
            <div class="mt-3 space-y-1 text-sm text-slate-600">
              @for (s of r.suggestions; track s) {
                <p>{{ s }}</p>
              }
            </div>
          }
          <div class="mt-4">
            <app-button type="button" size="sm" (click)="improve.emit()">Improve with AI</app-button>
          </div>
        </div>
      }
    </div>
  `,
})
export class ListingQualityComponent {
  private readonly ai = inject(AiService);

  @Input() title = '';
  @Input() description = '';
  @Input() brand = '';
  @Input() model = '';
  @Input() location = '';
  @Input() categoryId = '';
  @Input() price: number | null = null;
  @Input() condition: ProductCondition | null = null;
  @Input() imageCount = 0;

  @Output() improve = new EventEmitter<void>();

  loading = signal(false);
  result = signal<AiListingAnalyzerResponse | null>(null);

  analyze(): void {
    this.loading.set(true);
    this.ai
      .analyzeListing({
        title: this.title,
        description: this.description,
        brand: this.brand || null,
        model: this.model || null,
        location: this.location || null,
        categoryId: this.categoryId || null,
        price: this.price,
        condition: this.condition,
        imageCount: this.imageCount,
      })
      .subscribe({
        next: (res) => {
          this.loading.set(false);
          this.result.set(res);
        },
        error: () => {
          this.loading.set(false);
          this.result.set({
            score: 0,
            good: [],
            missing: ['Could not analyze listing'],
            suggestions: ['Try again in a moment.'],
            aiAvailable: false,
          });
        },
      });
  }
}
