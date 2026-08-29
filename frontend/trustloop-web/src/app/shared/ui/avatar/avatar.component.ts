import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';

export type AvatarSize = 'sm' | 'md' | 'lg';

@Component({
  selector: 'app-avatar',
  standalone: true,
  imports: [CommonModule],
  template: `
    @if (src) {
      <img [src]="src" [alt]="name" [class]="classes" class="rounded-full object-cover" />
    } @else {
      <div [class]="classes" class="flex items-center justify-center rounded-full bg-primary/10 font-semibold text-primary">
        {{ initials }}
      </div>
    }
  `,
})
export class AvatarComponent {
  @Input() name = '';
  @Input() src = '';
  @Input() size: AvatarSize = 'md';

  get initials(): string {
    return this.name
      .split(' ')
      .map((part) => part.charAt(0))
      .join('')
      .slice(0, 2)
      .toUpperCase();
  }

  get classes(): string {
    const sizes: Record<AvatarSize, string> = {
      sm: 'h-8 w-8 text-xs',
      md: 'h-10 w-10 text-sm',
      lg: 'h-14 w-14 text-base',
    };
    return sizes[this.size];
  }
}
