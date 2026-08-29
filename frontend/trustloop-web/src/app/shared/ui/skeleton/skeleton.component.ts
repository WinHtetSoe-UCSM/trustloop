import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-skeleton',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div [class]="classes" aria-hidden="true"></div>
  `,
})
export class SkeletonComponent {
  @Input() width = 'w-full';
  @Input() height = 'h-4';
  @Input() rounded: 'sm' | 'md' | 'lg' | 'full' = 'md';

  get classes(): string {
    const roundedMap = {
      sm: 'rounded',
      md: 'rounded-lg',
      lg: 'rounded-xl',
      full: 'rounded-full',
    };

    return `animate-pulse bg-slate-200 ${this.width} ${this.height} ${roundedMap[this.rounded]}`;
  }
}
