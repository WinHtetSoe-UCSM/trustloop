import { Component, Input } from '@angular/core';
import { DatePipe } from '@angular/common';
import { Review } from '../../../core/models/review.model';
import { RatingComponent } from '../../ui/rating/rating.component';
import { AvatarComponent } from '../../ui/avatar/avatar.component';
import { resolveMediaUrl } from '../../../core/utils/media-url';
import { EmptyStateComponent } from '../../ui/empty-state/empty-state.component';

@Component({
  selector: 'app-review-list',
  standalone: true,
  imports: [DatePipe, RatingComponent, AvatarComponent, EmptyStateComponent],
  template: `
    @if (reviews.length === 0) {
      <app-empty-state title="No reviews yet" description="Reviews from completed deals will show here." />
    } @else {
      <ul class="space-y-4">
        @for (r of reviews; track r.id) {
          <li class="rounded-2xl bg-white p-4 shadow-card">
            <div class="flex items-start gap-3">
              <app-avatar
                [name]="r.reviewerName"
                [src]="media(r.reviewerProfileImage)"
                size="sm"
              />
              <div class="min-w-0 flex-1">
                <div class="flex flex-wrap items-center justify-between gap-2">
                  <p class="font-medium text-charcoal">{{ r.reviewerName }}</p>
                  <p class="text-xs text-slate-400">{{ r.createdAt | date: 'mediumDate' }}</p>
                </div>
                <app-rating class="mt-1" [value]="r.rating" />
                <p class="mt-1 text-xs text-slate-500">{{ r.productTitle }}</p>
                @if (r.comment) {
                  <p class="mt-2 text-sm text-slate-600">{{ r.comment }}</p>
                }
              </div>
            </div>
          </li>
        }
      </ul>
    }
  `,
})
export class ReviewListComponent {
  @Input() reviews: Review[] = [];

  media(url: string | null | undefined): string {
    return resolveMediaUrl(url);
  }
}
