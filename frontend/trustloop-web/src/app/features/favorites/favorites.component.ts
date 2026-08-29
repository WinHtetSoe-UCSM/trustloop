import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ProductCardComponent } from '../../shared/components/product-card/product-card.component';
import { EmptyStateComponent } from '../../shared/ui/empty-state/empty-state.component';
import { ButtonComponent } from '../../shared/ui/button/button.component';
import { SkeletonComponent } from '../../shared/ui/skeleton/skeleton.component';
import { FavoriteService } from '../../core/services/favorite.service';
import { ProductListItem } from '../../core/models/product.model';

@Component({
  selector: 'app-favorites',
  standalone: true,
  imports: [
    RouterLink,
    ProductCardComponent,
    EmptyStateComponent,
    ButtonComponent,
    SkeletonComponent,
  ],
  template: `
    <section class="tl-container py-8">
      <h1 class="font-display text-3xl font-bold text-charcoal">Favorites</h1>
      <p class="mt-2 text-slate-500">Items you've saved for later.</p>

      @if (loading()) {
        <div class="mt-8 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          @for (_ of [1, 2, 3]; track $index) {
            <div class="overflow-hidden rounded-2xl bg-white shadow-card">
              <app-skeleton height="h-40" rounded="lg" />
              <div class="space-y-3 p-4">
                <app-skeleton height="h-4" width="w-3/4" />
                <app-skeleton height="h-4" width="w-1/2" />
              </div>
            </div>
          }
        </div>
      } @else if (error()) {
        <app-empty-state
          class="mt-8 block"
          title="Couldn't load favorites"
          [description]="error()!"
          [hasAction]="true"
        >
          <app-button action type="button" (click)="load()">Retry</app-button>
        </app-empty-state>
      } @else if (items().length === 0) {
        <app-empty-state
          class="mt-8 block"
          title="No favorites yet"
          description="Save items you love and they'll show up here."
          [hasAction]="true"
        >
          <a action routerLink="/products">
            <app-button>Browse products</app-button>
          </a>
        </app-empty-state>
      } @else {
        <div class="mt-8 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
          @for (item of items(); track item.id) {
            <app-product-card
              [product]="item"
              (favoriteChanged)="onFavoriteChanged($event)"
            />
          }
        </div>
      }
    </section>
  `,
})
export class FavoritesComponent implements OnInit {
  private readonly favoritesApi = inject(FavoriteService);

  readonly items = signal<ProductListItem[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.favoritesApi.getFavorites(1, 50).subscribe({
      next: (res) => {
        this.items.set(res.items);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err?.error?.message ?? 'Something went wrong.');
        this.loading.set(false);
      },
    });
  }

  onFavoriteChanged(event: { productId: string; isFavorite: boolean }): void {
    if (!event.isFavorite) {
      this.items.update((list) => list.filter((i) => i.id !== event.productId));
    }
  }
}
