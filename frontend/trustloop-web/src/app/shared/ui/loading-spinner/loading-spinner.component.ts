import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-loading-spinner',
  standalone: true,
  imports: [CommonModule],
  template: `
    <div [class]="containerClass" role="status" aria-label="Loading">
      <div
        class="animate-spin rounded-full border-2 border-slate-200 border-t-primary"
        [class]="sizeClass"
      ></div>
      @if (label) {
        <span class="text-sm text-slate-500">{{ label }}</span>
      }
    </div>
  `,
})
export class LoadingSpinnerComponent {
  @Input() size: 'sm' | 'md' | 'lg' = 'md';
  @Input() label = '';
  @Input() centered = true;

  get sizeClass(): string {
    const sizes = { sm: 'h-5 w-5', md: 'h-8 w-8', lg: 'h-12 w-12' };
    return sizes[this.size];
  }

  get containerClass(): string {
    return this.centered
      ? 'flex flex-col items-center justify-center gap-3 py-8'
      : 'inline-flex items-center gap-2';
  }
}
