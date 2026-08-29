import { Component, EventEmitter, Input, OnChanges, Output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ModalComponent } from '../../ui/modal/modal.component';
import { ButtonComponent } from '../../ui/button/button.component';
import { formatMmk } from '../../../core/utils/format-mmk';

@Component({
  selector: 'app-offer-modal',
  standalone: true,
  imports: [FormsModule, ModalComponent, ButtonComponent],
  template: `
    <app-modal [open]="open" [title]="title" (closed)="onCancel()">
      <div class="space-y-4">
        <div class="rounded-xl bg-slate-50 px-4 py-3 text-sm text-slate-600">
          Listed price
          <span class="ml-2 font-semibold text-charcoal">{{ formatPrice(listedPrice) }}</span>
        </div>

        <div class="space-y-1.5">
          <label class="block text-sm font-medium text-charcoal">Your offer (MMK)</label>
          <input
            type="number"
            min="1"
            [(ngModel)]="amount"
            class="block w-full rounded-xl border border-slate-200 bg-white px-4 py-2.5 text-sm text-charcoal shadow-card focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
            placeholder="Enter amount"
          />
        </div>

        <div class="space-y-1.5">
          <label class="block text-sm font-medium text-charcoal">Message (optional)</label>
          <textarea
            rows="3"
            [(ngModel)]="message"
            maxlength="1000"
            class="block w-full rounded-xl border border-slate-200 bg-white px-4 py-2.5 text-sm text-charcoal shadow-card focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
            placeholder="Add a note for the seller"
          ></textarea>
        </div>

        <div class="flex justify-end gap-2 pt-2">
          <app-button variant="ghost" type="button" [disabled]="submitting()" (click)="onCancel()">
            Cancel
          </app-button>
          <app-button type="button" [disabled]="!canSubmit || submitting()" (click)="onSubmit()">
            {{ submitting() ? 'Sending…' : submitLabel }}
          </app-button>
        </div>
      </div>
    </app-modal>
  `,
})
export class OfferModalComponent implements OnChanges {
  @Input() open = false;
  @Input() listedPrice = 0;
  @Input() title = 'Make an offer';
  @Input() submitLabel = 'Send offer';
  @Input() initialAmount: number | null = null;
  @Input() initialMessage = '';

  @Output() closed = new EventEmitter<void>();
  @Output() submitted = new EventEmitter<{ amount: number; message: string }>();

  amount: number | null = null;
  message = '';
  readonly submitting = signal(false);

  ngOnChanges(): void {
    if (this.open) {
      this.amount = this.initialAmount ?? this.listedPrice;
      this.message = this.initialMessage;
      this.submitting.set(false);
    }
  }

  get canSubmit(): boolean {
    return !!this.amount && this.amount > 0;
  }

  formatPrice(amount: number): string {
    return formatMmk(amount);
  }

  onCancel(): void {
    this.closed.emit();
  }

  onSubmit(): void {
    if (!this.canSubmit || this.submitting()) {
      return;
    }
    this.submitting.set(true);
    this.submitted.emit({
      amount: Number(this.amount),
      message: this.message.trim(),
    });
  }

  resetSubmitting(): void {
    this.submitting.set(false);
  }
}
