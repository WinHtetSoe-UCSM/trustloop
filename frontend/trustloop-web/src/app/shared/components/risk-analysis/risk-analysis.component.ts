import { Component, Input, OnChanges, SimpleChanges, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../ui/button/button.component';
import { AiService } from '../../../core/services/ai.service';
import { AiRiskAnalysisResponse } from '../../../core/models/ai.model';
import { formatMmk } from '../../../core/utils/format-mmk';

@Component({
  selector: 'app-risk-analysis',
  standalone: true,
  imports: [RouterLink, ButtonComponent],
  template: `
    <div class="rounded-2xl border border-slate-200 bg-white p-4 shadow-card">
      <div class="flex items-start justify-between gap-3">
        <div>
          <h3 class="font-display text-lg font-semibold text-charcoal">AI Safety Check</h3>
          <p class="mt-1 text-sm text-slate-500">Warning system only — not a guarantee of safety.</p>
        </div>
        @if (result()) {
          <span
            class="rounded-full px-3 py-1 text-xs font-semibold"
            [class.bg-emerald-100]="result()!.riskLevel === 'Low'"
            [class.text-emerald-800]="result()!.riskLevel === 'Low'"
            [class.bg-amber-100]="result()!.riskLevel === 'Medium'"
            [class.text-amber-800]="result()!.riskLevel === 'Medium'"
            [class.bg-red-100]="result()!.riskLevel === 'High'"
            [class.text-red-800]="result()!.riskLevel === 'High'"
            [attr.aria-label]="'Risk level ' + result()!.riskLevel"
          >
            {{ result()!.riskLevel }} Risk
          </span>
        }
      </div>

      @if (loading()) {
        <p class="mt-4 text-sm text-slate-500">Analyzing listing signals…</p>
      } @else if (result()) {
        <div class="mt-4 space-y-3 text-sm">
          @if (result()!.priceInsight) {
            <p><span class="font-medium text-charcoal">Price:</span> {{ result()!.priceInsight }}</p>
          }
          @if (result()!.safetyInsight) {
            <p><span class="font-medium text-charcoal">Safety:</span> {{ result()!.safetyInsight }}</p>
          }
          @if (result()!.indicators.length) {
            <div>
              <p class="font-medium text-charcoal">Potential warning signs</p>
              <ul class="mt-1 list-disc space-y-1 pl-5 text-slate-700">
                @for (item of result()!.indicators; track item) {
                  <li>{{ item }}</li>
                }
              </ul>
            </div>
          }
          @if (result()!.recommendations.length) {
            <div>
              <p class="font-medium text-charcoal">Recommended</p>
              <ul class="mt-1 list-disc space-y-1 pl-5 text-slate-700">
                @for (item of result()!.recommendations; track item) {
                  <li>{{ item }}</li>
                }
              </ul>
            </div>
          }
          @if (result()!.questionsToAsk.length) {
            <div>
              <p class="font-medium text-charcoal">Questions to ask seller</p>
              <ul class="mt-1 list-disc space-y-1 pl-5 text-slate-700">
                @for (item of result()!.questionsToAsk; track item) {
                  <li>{{ item }}</li>
                }
              </ul>
            </div>
          }
          @if (result()!.comparables.length) {
            <div>
              <p class="font-medium text-charcoal">Similar listings</p>
              <ul class="mt-1 space-y-1 text-slate-700">
                @for (c of result()!.comparables; track c.id) {
                  <li>
                    <a [routerLink]="['/products', c.id]" class="text-primary hover:underline">{{ c.title }}</a>
                    — {{ formatPrice(c.price) }}
                  </li>
                }
              </ul>
            </div>
          }
          <details class="rounded-xl bg-slate-50 p-3">
            <summary class="cursor-pointer font-medium text-charcoal">Why am I seeing this?</summary>
            <p class="mt-2 text-slate-600">{{ result()!.whyAmISeeingThis }}</p>
            <p class="mt-2 text-xs text-slate-500">
              AI safety analysis is only a warning system. It does not guarantee that a listing is safe or
              fraudulent. Always verify the item and seller independently.
            </p>
          </details>
        </div>
      } @else if (error()) {
        <p class="mt-4 text-sm text-slate-500">{{ error() }}</p>
        <app-button class="mt-3" type="button" size="sm" variant="secondary" (click)="load()">Retry</app-button>
      }
    </div>
  `,
})
export class RiskAnalysisComponent implements OnChanges {
  private readonly ai = inject(AiService);

  @Input() productId = '';

  loading = signal(false);
  result = signal<AiRiskAnalysisResponse | null>(null);
  error = signal<string | null>(null);

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['productId'] && this.productId) {
      this.load();
    }
  }

  load(): void {
    if (!this.productId) return;
    this.loading.set(true);
    this.error.set(null);
    this.ai.analyzeRisk({ productId: this.productId }).subscribe({
      next: (res) => {
        this.loading.set(false);
        this.result.set(res);
      },
      error: () => {
        this.loading.set(false);
        this.error.set('AI safety analysis is temporarily unavailable.');
      },
    });
  }

  formatPrice(value: number): string {
    return formatMmk(value);
  }
}
