import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-card',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div [class]="classes">
      @if (title) {
        <div class="mb-4 border-b border-slate-100 pb-3">
          <h3 class="text-base font-semibold text-charcoal">{{ title }}</h3>
          @if (subtitle) {
            <p class="mt-1 text-sm text-slate-500">{{ subtitle }}</p>
          }
        </div>
      }
      <ng-content />
    </div>
  `,
})
export class CardComponent {
  @Input() title = '';
  @Input() subtitle = '';
  @Input() padding: 'sm' | 'md' | 'lg' = 'md';

  get classes(): string {
    const paddingMap = {
      sm: 'p-4',
      md: 'p-6',
      lg: 'p-8',
    };

    return `rounded-2xl bg-white shadow-card ${paddingMap[this.padding]}`;
  }
}
