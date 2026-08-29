import { Component, inject } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { BadgeComponent } from '../../../shared/ui/badge/badge.component';
import { EmptyStateComponent } from '../../../shared/ui/empty-state/empty-state.component';

@Component({
  selector: 'app-product-detail',
  standalone: true,
  imports: [RouterLink, BadgeComponent, EmptyStateComponent],
  template: `
    <section class="tl-container py-8">
      <a routerLink="/products" class="mb-6 inline-block text-sm text-primary hover:underline"
        >&larr; Back to products</a
      >

      <div class="mb-6">
        <app-badge variant="primary">Product</app-badge>
        <h1 class="mt-2 font-display text-3xl font-bold text-charcoal">Product detail</h1>
        <p class="mt-2 text-slate-500">Requested id: {{ productId }}</p>
      </div>

      <app-empty-state
        title="Product details coming later"
        description="Full product pages, images, offers, and messaging are not part of Phase 1."
      />
    </section>
  `,
})
export class ProductDetailComponent {
  private readonly route = inject(ActivatedRoute);
  readonly productId = this.route.snapshot.paramMap.get('id') ?? 'unknown';
}
