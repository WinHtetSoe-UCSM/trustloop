import {
  Component,
  Input,
  Output,
  EventEmitter,
  OnChanges,
  SimpleChanges,
  inject,
  signal,
} from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { Router, RouterLink } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { BadgeComponent } from '../../ui/badge/badge.component';
import { AuthService } from '../../../core/services/auth.service';
import { FavoriteService } from '../../../core/services/favorite.service';
import { ToastService } from '../../../core/services/toast.service';
import {
  PRODUCT_CONDITION_LABELS,
  PRODUCT_STATUS_LABELS,
  ProductListItem,
  ProductStatus,
} from '../../../core/models/product.model';
import { formatMmk } from '../../../core/utils/format-mmk';
import { resolveMediaUrl } from '../../../core/utils/media-url';

@Component({
  selector: 'app-product-card',
  standalone: true,
  imports: [RouterLink, LucideAngularModule, BadgeComponent, DecimalPipe],
  template: `
    <article
      class="group relative flex h-full flex-col overflow-hidden rounded-2xl bg-white shadow-card transition hover:shadow-elevated"
    >
      <a [routerLink]="['/products', product.id]" class="relative block aspect-[4/3] overflow-hidden bg-slate-100">
        @if (imageUrl) {
          <img
            [src]="imageUrl"
            [alt]="product.title"
            class="h-full w-full object-cover transition duration-300 group-hover:scale-[1.03]"
            loading="lazy"
          />
        } @else {
          <div class="flex h-full w-full items-center justify-center text-slate-300">
            <lucide-icon name="image" [size]="40" />
          </div>
        }

        @if (showStatus && statusLabel) {
          <div class="absolute left-3 top-3">
            <app-badge [variant]="statusBadgeVariant">{{ statusLabel }}</app-badge>
          </div>
        }
      </a>

      <button
        type="button"
        class="absolute right-3 top-3 z-10 flex h-9 w-9 items-center justify-center rounded-full bg-white/95 text-slate-500 shadow-card transition hover:text-red-500"
        [attr.aria-label]="favorited() ? 'Remove from favorites' : 'Add to favorites'"
        [disabled]="favoriteBusy()"
        (click)="onFavoriteClick($event)"
      >
        <lucide-icon
          name="heart"
          [size]="18"
          [class]="favorited() ? 'fill-red-500 text-red-500' : 'text-slate-500'"
        />
      </button>

      <div class="flex flex-1 flex-col gap-2 p-4">
        <a [routerLink]="['/products', product.id]" class="block">
          <h3 class="line-clamp-2 font-display text-base font-semibold text-charcoal group-hover:text-primary">
            {{ product.title }}
          </h3>
        </a>

        <p class="font-semibold text-primary">{{ priceLabel }}</p>

        <div class="flex flex-wrap items-center gap-2 text-xs text-slate-500">
          <app-badge variant="default">{{ conditionLabel }}</app-badge>
          @if (product.location) {
            <span class="inline-flex items-center gap-1">
              <lucide-icon name="map-pin" [size]="12" />
              {{ product.location }}
            </span>
          }
        </div>

        <div class="mt-auto flex items-center justify-between gap-2 pt-2 text-xs text-slate-500">
          <span class="truncate">{{ product.sellerName }}</span>
          <span class="inline-flex shrink-0 items-center gap-1 text-primary">
            <lucide-icon name="shield" [size]="12" />
            {{ product.trustScore | number: '1.0-1' }}
          </span>
        </div>

        @if (showEditLink) {
          <a
            [routerLink]="['/sell/edit', product.id]"
            class="mt-2 inline-flex items-center gap-1 text-sm font-medium text-primary hover:underline"
          >
            <lucide-icon name="pencil" [size]="14" />
            Edit listing
          </a>
        }
      </div>
    </article>
  `,
})
export class ProductCardComponent implements OnChanges {
  private readonly auth = inject(AuthService);
  private readonly favorites = inject(FavoriteService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  @Input({ required: true }) product!: ProductListItem;
  @Input() showEditLink = false;
  @Input() showStatus = false;
  @Output() favoriteChanged = new EventEmitter<{ productId: string; isFavorite: boolean }>();

  readonly favorited = signal(false);
  readonly favoriteBusy = signal(false);

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['product'] && this.product) {
      this.favorited.set(!!this.product.isFavorite);
    }
  }

  get imageUrl(): string {
    return resolveMediaUrl(this.product.primaryImage);
  }

  get priceLabel(): string {
    return formatMmk(this.product.price);
  }

  get conditionLabel(): string {
    return PRODUCT_CONDITION_LABELS[this.product.condition] ?? 'Unknown';
  }

  get statusLabel(): string | null {
    return PRODUCT_STATUS_LABELS[this.product.status] ?? null;
  }

  get statusBadgeVariant(): 'success' | 'warning' | 'default' | 'primary' {
    switch (this.product.status) {
      case ProductStatus.Active:
        return 'success';
      case ProductStatus.Reserved:
        return 'warning';
      case ProductStatus.Sold:
        return 'default';
      case ProductStatus.Hidden:
        return 'primary';
      default:
        return 'default';
    }
  }

  onFavoriteClick(event: Event): void {
    event.preventDefault();
    event.stopPropagation();

    if (!this.auth.isAuthenticated()) {
      this.router.navigate(['/login']);
      return;
    }

    if (this.favoriteBusy()) {
      return;
    }

    const previous = this.favorited();
    const next = !previous;
    this.favorited.set(next);
    this.favoriteBusy.set(true);

    const request$ = next
      ? this.favorites.addFavorite(this.product.id)
      : this.favorites.removeFavorite(this.product.id);

    request$.subscribe({
      next: () => {
        this.product.isFavorite = next;
        this.favoriteChanged.emit({ productId: this.product.id, isFavorite: next });
        this.favoriteBusy.set(false);
      },
      error: () => {
        this.favorited.set(previous);
        this.toast.error(next ? 'Could not save favorite.' : 'Could not remove favorite.');
        this.favoriteBusy.set(false);
      },
    });
  }
}
