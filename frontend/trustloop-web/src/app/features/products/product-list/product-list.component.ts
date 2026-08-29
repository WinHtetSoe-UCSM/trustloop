import { Component } from '@angular/core';
import { BadgeComponent } from '../../../shared/ui/badge/badge.component';
import { EmptyStateComponent } from '../../../shared/ui/empty-state/empty-state.component';

@Component({
  selector: 'app-product-list',
  standalone: true,
  imports: [BadgeComponent, EmptyStateComponent],
  template: `
    <section class="tl-container py-8">
      <div class="mb-8">
        <app-badge variant="primary">Browse</app-badge>
        <h1 class="mt-2 font-display text-3xl font-bold text-charcoal">All Products</h1>
        <p class="mt-2 text-slate-500">Product listings will appear here in a later phase.</p>
      </div>

      <app-empty-state
        title="No products yet"
        description="The catalog API and listings are not part of Phase 1."
      />
    </section>
  `,
})
export class ProductListComponent {}
