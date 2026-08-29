import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { CardComponent } from '../../../shared/ui/card/card.component';
import { EmptyStateComponent } from '../../../shared/ui/empty-state/empty-state.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { SkeletonComponent } from '../../../shared/ui/skeleton/skeleton.component';
import { ProductCardComponent } from '../../../shared/components/product-card/product-card.component';
import { TrustScoreComponent } from '../../../shared/components/trust-score/trust-score.component';
import { BadgeComponent } from '../../../shared/ui/badge/badge.component';
import { ProductService } from '../../../core/services/product.service';
import { OfferService } from '../../../core/services/offer.service';
import { ConversationService } from '../../../core/services/conversation.service';
import { AuthService } from '../../../core/services/auth.service';
import { UserProfileService } from '../../../core/services/user-profile.service';
import { ToastService } from '../../../core/services/toast.service';
import {
  PRODUCT_STATUS_LABELS,
  ProductListItem,
  ProductStatus,
} from '../../../core/models/product.model';
import { OfferStatus } from '../../../core/models/offer.model';
import { PaginatedResponse } from '../../../core/models/paginated-response.model';

@Component({
  selector: 'app-seller-dashboard',
  standalone: true,
  imports: [
    RouterLink,
    CardComponent,
    EmptyStateComponent,
    ButtonComponent,
    SkeletonComponent,
    ProductCardComponent,
    TrustScoreComponent,
    BadgeComponent,
  ],
  template: `
    <section class="tl-container py-8">
      <div class="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h1 class="font-display text-3xl font-bold text-charcoal">Seller Dashboard</h1>
          <p class="mt-2 text-slate-500">Manage your listings and sales.</p>
        </div>
        <div class="flex flex-wrap gap-2">
          <a routerLink="/seller/offers">
            <app-button variant="secondary">Offers inbox</app-button>
          </a>
          <a routerLink="/messages">
            <app-button variant="secondary">Messages</app-button>
          </a>
          <a routerLink="/sell">
            <app-button>New listing</app-button>
          </a>
        </div>
      </div>

      <div class="mt-8 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        @for (stat of stats(); track stat.label) {
          <app-card [title]="stat.label">
            <p class="text-3xl font-bold text-primary">{{ loading() ? '—' : stat.value }}</p>
          </app-card>
        }
      </div>

      @if (trustScore() != null) {
        <div class="mt-6 rounded-2xl bg-white p-5 shadow-card">
          <p class="mb-3 text-sm font-medium text-slate-500">Your trust score</p>
          <app-trust-score
            [score]="trustScore()!"
            [averageRating]="averageRating()"
            [reviewCount]="reviewCount()"
            [completedTransactions]="completedDeals()"
            [isVerified]="isVerified()"
          />
        </div>
      }

      <div class="mt-10">
        <h2 class="font-display text-xl font-semibold text-charcoal">Your listings</h2>

        @if (loading()) {
          <div class="mt-4 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            @for (_ of [1, 2, 3]; track $index) {
              <app-skeleton height="h-56" rounded="lg" />
            }
          </div>
        } @else if (listings().length === 0) {
          <app-empty-state
            class="mt-4 block"
            title="No listings yet"
            description="Create your first listing to start selling on TrustLoop."
            [hasAction]="true"
          >
            <a action routerLink="/sell">
              <app-button>Sell an item</app-button>
            </a>
          </app-empty-state>
        } @else {
          <div class="mt-4 space-y-3">
            @for (item of listings(); track item.id) {
              <div class="flex flex-wrap items-center gap-4 rounded-2xl bg-white p-4 shadow-card">
                <div class="min-w-0 flex-1">
                  <div class="flex flex-wrap items-center gap-2">
                    <a
                      [routerLink]="['/products', item.id]"
                      class="font-semibold text-charcoal hover:text-primary"
                    >
                      {{ item.title }}
                    </a>
                    <app-badge [variant]="statusVariant(item.status)">
                      {{ statusLabel(item.status) }}
                    </app-badge>
                  </div>
                  <p class="mt-1 text-sm text-slate-500">{{ item.categoryName }} · {{ item.location }}</p>
                </div>
                <div class="flex flex-wrap gap-2">
                  <a [routerLink]="['/sell/edit', item.id]">
                    <app-button size="sm" variant="secondary">Edit</app-button>
                  </a>
                  @if (canMarkSold(item)) {
                    <app-button
                      size="sm"
                      [disabled]="markingId() === item.id"
                      (click)="markSold(item)"
                    >
                      Mark sold
                    </app-button>
                  }
                </div>
              </div>
            }
          </div>

          <div class="mt-8 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            @for (item of listings().slice(0, 6); track item.id) {
              <app-product-card [product]="item" [showEditLink]="true" [showStatus]="true" />
            }
          </div>
        }
      </div>
    </section>
  `,
})
export class SellerDashboardComponent implements OnInit {
  private readonly productsApi = inject(ProductService);
  private readonly offersApi = inject(OfferService);
  private readonly conversationsApi = inject(ConversationService);
  private readonly auth = inject(AuthService);
  private readonly profiles = inject(UserProfileService);
  private readonly toast = inject(ToastService);

  readonly listings = signal<ProductListItem[]>([]);
  readonly loading = signal(true);
  readonly markingId = signal<string | null>(null);
  readonly trustScore = signal<number | null>(null);
  readonly averageRating = signal(0);
  readonly reviewCount = signal(0);
  readonly completedDeals = signal(0);
  readonly isVerified = signal(false);
  readonly stats = signal([
    { label: 'Active listings', value: '0' },
    { label: 'Pending offers', value: '0' },
    { label: 'Unread messages', value: '0' },
    { label: 'Sold', value: '0' },
  ]);

  ngOnInit(): void {
    this.reload();
  }

  statusLabel(status: ProductStatus): string {
    return PRODUCT_STATUS_LABELS[status] ?? 'Unknown';
  }

  statusVariant(status: ProductStatus): 'success' | 'warning' | 'default' | 'primary' {
    switch (status) {
      case ProductStatus.Active:
        return 'success';
      case ProductStatus.Reserved:
        return 'warning';
      case ProductStatus.Sold:
        return 'primary';
      default:
        return 'default';
    }
  }

  canMarkSold(item: ProductListItem): boolean {
    return item.status === ProductStatus.Active;
  }

  markSold(item: ProductListItem): void {
    if (!this.canMarkSold(item)) {
      this.toast.error('Reserved listings cannot be marked sold here.');
      return;
    }

    this.markingId.set(item.id);
    this.productsApi.getProduct(item.id).subscribe({
      next: (detail) => {
        this.productsApi
          .updateProduct(item.id, {
            categoryId: detail.category.id,
            title: detail.title,
            description: detail.description,
            price: detail.price,
            condition: detail.condition,
            brand: detail.brand,
            model: detail.model,
            location: detail.location ?? '',
            status: ProductStatus.Sold,
          })
          .subscribe({
            next: () => {
              this.toast.success('Listing marked as sold.');
              this.markingId.set(null);
              this.reload();
            },
            error: (err) => {
              this.markingId.set(null);
              this.toast.error(err?.error?.message ?? 'Could not update listing.');
            },
          });
      },
      error: () => {
        this.markingId.set(null);
        this.toast.error('Could not load listing.');
      },
    });
  }

  private reload(): void {
    this.loading.set(true);
    const emptyListings: PaginatedResponse<ProductListItem> = {
      items: [],
      page: 1,
      pageSize: 20,
      totalItems: 0,
      totalPages: 0,
    };
    const emptyOffers: PaginatedResponse<{ status: OfferStatus }> = {
      items: [],
      page: 1,
      pageSize: 20,
      totalItems: 0,
      totalPages: 0,
    };
    const emptyConversations: PaginatedResponse<{ unreadCount: number }> = {
      items: [],
      page: 1,
      pageSize: 20,
      totalItems: 0,
      totalPages: 0,
    };

    forkJoin({
      listings: this.productsApi.getMyListings(1, 50).pipe(catchError(() => of(emptyListings))),
      offers: this.offersApi.getReceived(1, 50).pipe(catchError(() => of(emptyOffers))),
      conversations: this.conversationsApi
        .list(1, 50)
        .pipe(catchError(() => of(emptyConversations))),
    }).subscribe({
      next: ({ listings, offers, conversations }) => {
        this.listings.set(listings.items);
        const active = listings.items.filter((l) => l.status === ProductStatus.Active).length;
        const sold = listings.items.filter((l) => l.status === ProductStatus.Sold).length;
        const pendingOffers = offers.items.filter((o) => o.status === OfferStatus.Pending).length;
        const unread = conversations.items.reduce((s, c) => s + (c.unreadCount || 0), 0);

        this.stats.set([
          { label: 'Active listings', value: String(active) },
          { label: 'Pending offers', value: String(pendingOffers) },
          { label: 'Unread messages', value: String(unread) },
          { label: 'Sold', value: String(sold) },
        ]);
        this.loading.set(false);
      },
      error: () => this.loading.set(false),
    });

    const userId = this.auth.currentUser()?.id;
    if (userId) {
      this.profiles.getPublicProfile(userId).subscribe({
        next: (p) => {
          this.trustScore.set(p.trustScore);
          this.averageRating.set(p.averageRating);
          this.reviewCount.set(p.reviewCount);
          this.completedDeals.set(p.completedTransactionCount);
          this.isVerified.set(p.isVerified);
        },
      });
    }
  }
}
