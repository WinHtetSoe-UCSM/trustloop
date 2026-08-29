import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../shared/ui/button/button.component';
import { BadgeComponent } from '../../shared/ui/badge/badge.component';
import { EmptyStateComponent } from '../../shared/ui/empty-state/empty-state.component';
import { SkeletonComponent } from '../../shared/ui/skeleton/skeleton.component';
import { ProductCardComponent } from '../../shared/components/product-card/product-card.component';
import { ProductService } from '../../core/services/product.service';
import { ProductListItem } from '../../core/models/product.model';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [
    RouterLink,
    ButtonComponent,
    BadgeComponent,
    EmptyStateComponent,
    SkeletonComponent,
    ProductCardComponent,
  ],
  template: `
    <section class="tl-container py-10 md:py-16">
      <div class="mx-auto max-w-3xl text-center">
        <app-badge variant="primary">Trusted marketplace</app-badge>
        <h1 class="mt-4 font-display text-4xl font-bold tracking-tight text-charcoal md:text-5xl">
          Buy &amp; sell with confidence on TrustLoop
        </h1>
        <p class="mt-4 text-lg text-slate-600">
          Discover great deals from verified sellers. List your items in minutes.
        </p>
        <div class="mt-8 flex flex-col items-center justify-center gap-3 sm:flex-row">
          <a routerLink="/products">
            <app-button size="lg">Browse Items</app-button>
          </a>
          <a routerLink="/sell">
            <app-button variant="secondary" size="lg">Start Selling</app-button>
          </a>
        </div>
      </div>

      <div class="mt-16">
        <div class="mb-6 flex items-end justify-between gap-4">
          <div>
            <h2 class="font-display text-2xl font-semibold text-charcoal">Featured listings</h2>
            <p class="mt-1 text-sm text-slate-500">Fresh finds from the TrustLoop marketplace.</p>
          </div>
          <a routerLink="/products" class="hidden text-sm font-medium text-primary hover:underline sm:inline">
            View all
          </a>
        </div>

        @if (loading()) {
          <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            @for (_ of [1, 2, 3, 4]; track $index) {
              <div class="overflow-hidden rounded-2xl bg-white shadow-card">
                <app-skeleton height="h-40" rounded="lg" />
                <div class="space-y-3 p-4">
                  <app-skeleton height="h-4" width="w-3/4" />
                  <app-skeleton height="h-4" width="w-1/2" />
                </div>
              </div>
            }
          </div>
        } @else if (featured().length === 0) {
          <app-empty-state
            title="No listings yet"
            description="Be the first to list something on TrustLoop."
            [hasAction]="true"
          >
            <a action routerLink="/sell">
              <app-button>Start Selling</app-button>
            </a>
          </app-empty-state>
        } @else {
          <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            @for (item of featured(); track item.id) {
              <app-product-card [product]="item" />
            }
          </div>
        }
      </div>
    </section>
  `,
})
export class HomeComponent implements OnInit {
  private readonly productsApi = inject(ProductService);

  readonly featured = signal<ProductListItem[]>([]);
  readonly loading = signal(true);

  ngOnInit(): void {
    this.productsApi.getProducts({ pageSize: 8, sort: 'newest' }).subscribe({
      next: (res) => {
        this.featured.set(res.items);
        this.loading.set(false);
      },
      error: () => {
        this.featured.set([]);
        this.loading.set(false);
      },
    });
  }
}
