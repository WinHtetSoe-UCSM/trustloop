import { Component, Input } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { LucideAngularModule } from 'lucide-angular';
import { RatingComponent } from '../../ui/rating/rating.component';
import { BadgeComponent } from '../../ui/badge/badge.component';
import { TrustScoreSummary } from '../../../core/models/trust-score.model';

@Component({
  selector: 'app-trust-score',
  standalone: true,
  imports: [DecimalPipe, LucideAngularModule, RatingComponent, BadgeComponent],
  template: `
    <div class="flex flex-wrap items-center gap-3">
      <div class="inline-flex items-center gap-1.5 rounded-xl bg-primary/10 px-3 py-2 text-primary">
        <lucide-icon name="shield" [size]="18" />
        <span class="text-lg font-bold">{{ score | number: '1.0-1' }}</span>
      </div>
      @if (showDetails) {
        <div class="space-y-1">
          <div class="flex items-center gap-2">
            <app-rating [value]="Math.round(averageRating)" />
            <span class="text-sm text-slate-600">
              {{ averageRating | number: '1.0-1' }}
              <span class="text-slate-400">({{ reviewCount }} reviews)</span>
            </span>
          </div>
          @if (completedTransactions != null) {
            <p class="text-xs text-slate-500">{{ completedTransactions }} completed deals</p>
          }
        </div>
      }
      @if (isVerified) {
        <app-badge variant="success">Verified</app-badge>
      }
    </div>
  `,
})
export class TrustScoreComponent {
  readonly Math = Math;

  @Input() score = 0;
  @Input() averageRating = 0;
  @Input() reviewCount = 0;
  @Input() completedTransactions: number | null = null;
  @Input() isVerified = false;
  @Input() showDetails = true;

  @Input() set summary(value: TrustScoreSummary | null) {
    if (!value) {
      return;
    }
    this.score = value.score;
    this.averageRating = value.averageRating;
    this.reviewCount = value.reviewCount;
    this.completedTransactions = value.completedTransactionCount;
    this.isVerified = value.isVerified;
  }
}
