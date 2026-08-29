import { Component, EventEmitter, Input, OnChanges, Output, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ModalComponent } from '../../ui/modal/modal.component';
import { ButtonComponent } from '../../ui/button/button.component';
import { ReportReason, REPORT_REASON_LABELS } from '../../../core/models/report.model';

@Component({
  selector: 'app-report-modal',
  standalone: true,
  imports: [FormsModule, ModalComponent, ButtonComponent],
  template: `
    <app-modal [open]="open" title="Report" (closed)="onCancel()">
      <div class="space-y-4">
        <div class="space-y-1.5">
          <label class="block text-sm font-medium text-charcoal">Reason</label>
          <select
            [(ngModel)]="reason"
            class="block w-full rounded-xl border border-slate-200 bg-white px-4 py-2.5 text-sm shadow-card focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
          >
            @for (opt of reasonOptions; track opt.value) {
              <option [ngValue]="opt.value">{{ opt.label }}</option>
            }
          </select>
        </div>
        <div class="space-y-1.5">
          <label class="block text-sm font-medium text-charcoal">Details (optional)</label>
          <textarea
            rows="4"
            [(ngModel)]="description"
            maxlength="2000"
            class="block w-full rounded-xl border border-slate-200 px-4 py-2.5 text-sm focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
            placeholder="Tell us what happened"
          ></textarea>
        </div>
        <div class="flex justify-end gap-2">
          <app-button variant="ghost" type="button" [disabled]="submitting()" (click)="onCancel()">
            Cancel
          </app-button>
          <app-button type="button" variant="danger" [disabled]="submitting()" (click)="onSubmit()">
            {{ submitting() ? 'Sending…' : 'Submit report' }}
          </app-button>
        </div>
      </div>
    </app-modal>
  `,
})
export class ReportModalComponent implements OnChanges {
  @Input() open = false;
  @Input() productId: string | null = null;
  @Input() reportedUserId: string | null = null;

  @Output() closed = new EventEmitter<void>();
  @Output() submitted = new EventEmitter<{
    productId: string | null;
    reportedUserId: string | null;
    reason: ReportReason;
    description: string;
  }>();

  reason: ReportReason = ReportReason.SuspiciousListing;
  description = '';
  readonly submitting = signal(false);

  readonly reasonOptions = Object.values(ReportReason)
    .filter((v): v is ReportReason => typeof v === 'number')
    .map((value) => ({ value, label: REPORT_REASON_LABELS[value] }));

  ngOnChanges(): void {
    if (this.open) {
      this.reason = ReportReason.SuspiciousListing;
      this.description = '';
      this.submitting.set(false);
    }
  }

  onCancel(): void {
    this.closed.emit();
  }

  onSubmit(): void {
    if (this.submitting()) {
      return;
    }
    this.submitting.set(true);
    this.submitted.emit({
      productId: this.productId,
      reportedUserId: this.reportedUserId,
      reason: this.reason,
      description: this.description.trim(),
    });
  }

  resetSubmitting(): void {
    this.submitting.set(false);
  }
}
