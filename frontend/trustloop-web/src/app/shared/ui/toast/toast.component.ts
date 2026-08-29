import { Component, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { LucideAngularModule } from 'lucide-angular';
import { ToastService, ToastType } from '../../../core/services/toast.service';

@Component({
  selector: 'app-toast',
  standalone: true,
  imports: [CommonModule, LucideAngularModule],
  template: `
    <div class="pointer-events-none fixed right-4 top-4 z-[100] flex w-full max-w-sm flex-col gap-2">
      @for (toast of toastService.toasts(); track toast.id) {
        <div
          class="pointer-events-auto flex items-start gap-3 rounded-xl border bg-white p-4 shadow-elevated"
          [class]="borderClass(toast.type)"
          role="alert"
        >
          <lucide-icon [name]="iconName(toast.type)" [size]="20" [class]="iconClass(toast.type)" />
          <p class="flex-1 text-sm text-charcoal">{{ toast.message }}</p>
          <button
            type="button"
            class="rounded p-0.5 text-slate-400 hover:text-charcoal"
            (click)="toastService.dismiss(toast.id)"
            aria-label="Dismiss"
          >
            <lucide-icon name="x" [size]="16" />
          </button>
        </div>
      }
    </div>
  `,
})
export class ToastComponent {
  readonly toastService = inject(ToastService);

  iconName(type: ToastType): string {
    const map: Record<ToastType, string> = {
      success: 'check-circle',
      error: 'alert-circle',
      info: 'info',
    };
    return map[type];
  }

  iconClass(type: ToastType): string {
    const map: Record<ToastType, string> = {
      success: 'text-emerald-600',
      error: 'text-red-600',
      info: 'text-primary',
    };
    return map[type];
  }

  borderClass(type: ToastType): string {
    const map: Record<ToastType, string> = {
      success: 'border-emerald-200',
      error: 'border-red-200',
      info: 'border-slate-200',
    };
    return map[type];
  }
}
