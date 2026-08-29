import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-empty-state',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div class="flex flex-col items-center justify-center rounded-2xl border border-dashed border-slate-200 bg-white/60 px-6 py-12 text-center">
      <div class="mb-4 flex h-14 w-14 items-center justify-center rounded-full bg-primary/10 text-primary">
        @if (icon) {
          <span class="text-lg font-semibold">{{ icon }}</span>
        } @else {
          <span class="h-3 w-3 rounded-full bg-primary/40"></span>
        }
      </div>
      <h3 class="text-lg font-semibold text-charcoal">{{ title }}</h3>
      @if (description) {
        <p class="mt-2 max-w-sm text-sm text-slate-500">{{ description }}</p>
      }
      @if (hasAction) {
        <div class="mt-6">
          <ng-content select="[action]" />
        </div>
      }
    </div>
  `,
})
export class EmptyStateComponent {
  @Input() title = 'Nothing here yet';
  @Input() description = '';
  @Input() icon = '';
  @Input() hasAction = false;
}
