import { Component, Input, Output, EventEmitter } from '@angular/core';
import { CommonModule } from '@angular/common';
import { LucideAngularModule } from 'lucide-angular';

@Component({
  selector: 'app-modal',
  standalone: true,
  imports: [CommonModule, LucideAngularModule],
  template: `
    @if (open) {
      <div class="fixed inset-0 z-50 flex items-center justify-center p-4">
        <button
          type="button"
          class="absolute inset-0 bg-charcoal/40 backdrop-blur-sm"
          aria-label="Close modal"
          (click)="closeModal()"
        ></button>
        <div
          class="relative z-10 w-full max-w-lg rounded-2xl bg-white p-6 shadow-elevated"
          role="dialog"
          aria-modal="true"
          [attr.aria-label]="title"
        >
          <div class="mb-4 flex items-start justify-between gap-4">
            @if (title) {
              <h2 class="text-lg font-semibold text-charcoal">{{ title }}</h2>
            }
            <button
              type="button"
              class="rounded-lg p-1 text-slate-500 hover:bg-slate-100 hover:text-charcoal"
              aria-label="Close"
              (click)="closeModal()"
            >
              <lucide-icon name="x" [size]="20" />
            </button>
          </div>
          <ng-content />
        </div>
      </div>
    }
  `,
})
export class ModalComponent {
  @Input() open = false;
  @Input() title = '';
  @Output() closed = new EventEmitter<void>();

  closeModal(): void {
    this.closed.emit();
  }
}
