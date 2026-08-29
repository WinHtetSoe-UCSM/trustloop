import { Component } from '@angular/core';
import { EmptyStateComponent } from '../../shared/ui/empty-state/empty-state.component';

@Component({
  selector: 'app-favorites',
  standalone: true,
  imports: [EmptyStateComponent],
  template: `
    <section class="tl-container py-8">
      <h1 class="font-display text-3xl font-bold text-charcoal">Favorites</h1>
      <p class="mt-2 text-slate-500">Items you've saved for later.</p>
      <app-empty-state
        class="mt-8 block"
        title="No favorites yet"
        description="Save items you love and they'll show up here."

      />
    </section>
  `,
})
export class FavoritesComponent {}
