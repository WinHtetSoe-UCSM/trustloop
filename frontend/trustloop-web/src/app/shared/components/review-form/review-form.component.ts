import { Component, EventEmitter, Input, Output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { LucideAngularModule } from 'lucide-angular';
import { ButtonComponent } from '../../ui/button/button.component';

@Component({
  selector: 'app-review-form',
  standalone: true,
  imports: [FormsModule, LucideAngularModule, ButtonComponent],
  template: `
    <form class="space-y-4 rounded-2xl bg-white p-4 shadow-card" (ngSubmit)="onSubmit()">
      <h3 class="font-semibold text-charcoal">Leave a review</h3>
      <div class="flex items-center gap-1">
        @for (star of stars; track star) {
          <button
            type="button"
            class="p-0.5"
            [attr.aria-label]="'Rate ' + star"
            (click)="rating = star"
          >
            <lucide-icon
              name="star"
              [size]="22"
              [class]="star <= rating ? 'fill-accent text-accent' : 'text-slate-300'"
            />
          </button>
        }
      </div>
      <textarea
        rows="3"
        [(ngModel)]="comment"
        name="comment"
        maxlength="1000"
        placeholder="Share your experience (optional)"
        class="block w-full rounded-xl border border-slate-200 px-4 py-2.5 text-sm focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
      ></textarea>
      <app-button type="submit" [disabled]="rating < 1 || submitting()">
        {{ submitting() ? 'Submitting…' : 'Submit review' }}
      </app-button>
    </form>
  `,
})
export class ReviewFormComponent {
  @Input() transactionId = '';
  @Output() submitted = new EventEmitter<{ transactionId: string; rating: number; comment: string }>();

  readonly stars = [1, 2, 3, 4, 5];
  rating = 0;
  comment = '';
  readonly submitting = signal(false);

  onSubmit(): void {
    if (this.rating < 1 || !this.transactionId || this.submitting()) {
      return;
    }
    this.submitting.set(true);
    this.submitted.emit({
      transactionId: this.transactionId,
      rating: this.rating,
      comment: this.comment.trim(),
    });
  }

  reset(): void {
    this.rating = 0;
    this.comment = '';
    this.submitting.set(false);
  }

  resetSubmitting(): void {
    this.submitting.set(false);
  }
}
