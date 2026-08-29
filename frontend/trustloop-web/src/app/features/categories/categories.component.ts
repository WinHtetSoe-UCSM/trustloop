import { Component } from '@angular/core';
import { CardComponent } from '../../shared/ui/card/card.component';
import { EmptyStateComponent } from '../../shared/ui/empty-state/empty-state.component';

@Component({
  selector: 'app-categories',
  standalone: true,
  imports: [CardComponent, EmptyStateComponent],
  template: `
    <section class="tl-container py-8">
      <h1 class="font-display text-3xl font-bold text-charcoal">Categories</h1>
      <p class="mt-2 text-slate-500">Browse by category — coming in Phase 2.</p>

      <div class="mt-8 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        @for (cat of categories; track cat) {
          <app-card [title]="cat">
            <div class="aspect-square rounded-xl bg-slate-100"></div>
          </app-card>
        }
      </div>

      <app-empty-state
        class="mt-8 block"
        title="Category browsing"
        description="Full category navigation and filtering will be available in Phase 2."

      />
    </section>
  `,
})
export class CategoriesComponent {
  readonly categories = ['Electronics', 'Fashion', 'Home & Garden', 'Sports', 'Books', 'Toys', 'Automotive', 'Other'];
}
