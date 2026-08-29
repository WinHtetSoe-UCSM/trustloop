import { Component, Input } from '@angular/core';
import { CommonModule } from '@angular/common';
import { LucideAngularModule } from 'lucide-angular';

@Component({
  selector: 'app-rating',
  standalone: true,
  imports: [CommonModule, LucideAngularModule],
  template: `
    <div class="inline-flex items-center gap-0.5" [attr.aria-label]="'Rating: ' + value + ' out of 5'">
      @for (star of stars; track $index) {
        <lucide-icon
          name="star"
          [size]="size"
          [class]="star <= value ? 'fill-accent text-accent' : 'text-slate-300'"
        />
      }
    </div>
  `,
})
export class RatingComponent {
  @Input() value = 0;
  @Input() size = 16;

  readonly stars = [1, 2, 3, 4, 5];
}
