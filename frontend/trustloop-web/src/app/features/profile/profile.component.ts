import { Component, OnInit, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { forkJoin, of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { CardComponent } from '../../shared/ui/card/card.component';
import { AvatarComponent } from '../../shared/ui/avatar/avatar.component';
import { ButtonComponent } from '../../shared/ui/button/button.component';
import { EmptyStateComponent } from '../../shared/ui/empty-state/empty-state.component';
import { SkeletonComponent } from '../../shared/ui/skeleton/skeleton.component';
import { ProductCardComponent } from '../../shared/components/product-card/product-card.component';
import { AuthService } from '../../core/services/auth.service';
import { ProductService } from '../../core/services/product.service';
import { OfferService } from '../../core/services/offer.service';
import { FavoriteService } from '../../core/services/favorite.service';
import { ConversationService } from '../../core/services/conversation.service';
import { TransactionService } from '../../core/services/transaction.service';
import { ProductListItem } from '../../core/models/product.model';
import { OfferStatus } from '../../core/models/offer.model';
import { TransactionStatus } from '../../core/models/transaction.model';
import { resolveMediaUrl } from '../../core/utils/media-url';
import { Offer } from '../../core/models/offer.model';
import { Conversation } from '../../core/models/conversation.model';
import { Transaction } from '../../core/models/transaction.model';
import { PaginatedResponse } from '../../core/models/paginated-response.model';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [
    RouterLink,
    CardComponent,
    AvatarComponent,
    ButtonComponent,
    EmptyStateComponent,
    SkeletonComponent,
    ProductCardComponent,
  ],
  template: `
    <section class="tl-container py-8">
      <h1 class="font-display text-3xl font-bold text-charcoal">Profile</h1>

      <app-card class="mt-8 block" title="Your Account">
        <div class="flex items-center gap-4">
          <app-avatar [name]="displayName" [src]="avatarUrl" size="lg" />
          <div>
            <p class="font-semibold text-charcoal">{{ displayName }}</p>
            <p class="text-sm text-slate-500">{{ email }}</p>
          </div>
        </div>

        <div class="mt-6 flex flex-wrap gap-3">
          <a routerLink="/sell">
            <app-button>Sell an item</app-button>
          </a>
          <a routerLink="/seller/dashboard">
            <app-button variant="secondary">Seller Dashboard</app-button>
          </a>
          <a routerLink="/profile/offers">
            <app-button variant="secondary">My Offers</app-button>
          </a>
          <app-button variant="ghost" (click)="logout()">Sign Out</app-button>
        </div>
      </app-card>

      <div class="mt-8 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
        @for (stat of stats(); track stat.label) {
          <a [routerLink]="stat.link" class="block rounded-2xl bg-white p-5 shadow-card transition hover:shadow-elevated">
            <p class="text-sm text-slate-500">{{ stat.label }}</p>
            <p class="mt-2 text-3xl font-bold text-primary">{{ statsLoading() ? '—' : stat.value }}</p>
          </a>
        }
      </div>

      <div class="mt-10">
        <div class="mb-4 flex items-center justify-between gap-3">
          <h2 class="font-display text-xl font-semibold text-charcoal">My Listings</h2>
          <a routerLink="/sell" class="text-sm font-medium text-primary hover:underline">New listing</a>
        </div>

        @if (listingsLoading()) {
          <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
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
        } @else if (listings().length === 0) {
          <app-empty-state
            title="No listings yet"
            description="Start selling to reach buyers across Myanmar."
            [hasAction]="true"
          >
            <a action routerLink="/sell">
              <app-button>Sell an item</app-button>
            </a>
          </app-empty-state>
        } @else {
          <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            @for (item of listings(); track item.id) {
              <app-product-card [product]="item" [showEditLink]="true" [showStatus]="true" />
            }
          </div>
        }
      </div>
    </section>
  `,
})
export class ProfileComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly productsApi = inject(ProductService);
  private readonly offersApi = inject(OfferService);
  private readonly favoritesApi = inject(FavoriteService);
  private readonly conversationsApi = inject(ConversationService);
  private readonly transactionsApi = inject(TransactionService);
  private readonly router = inject(Router);

  readonly listings = signal<ProductListItem[]>([]);
  readonly listingsLoading = signal(true);
  readonly statsLoading = signal(true);
  readonly stats = signal([
    { label: 'Active offers', value: '0', link: '/profile/offers' },
    { label: 'Completed purchases', value: '0', link: '/profile' },
    { label: 'Favorites', value: '0', link: '/favorites' },
    { label: 'Unread messages', value: '0', link: '/messages' },
  ]);

  get displayName(): string {
    return this.auth.currentUser()?.name ?? 'TrustLoop User';
  }

  get email(): string {
    return this.auth.currentUser()?.email ?? '';
  }

  get avatarUrl(): string {
    return resolveMediaUrl(this.auth.currentUser()?.profileImage);
  }

  ngOnInit(): void {
    this.productsApi.getMyListings(1, 50).subscribe({
      next: (res) => {
        this.listings.set(res.items);
        this.listingsLoading.set(false);
      },
      error: () => {
        this.listings.set([]);
        this.listingsLoading.set(false);
      },
    });

    this.loadStats();
  }

  logout(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }

  private loadStats(): void {
    this.statsLoading.set(true);

    const emptyOffers: PaginatedResponse<Offer> = {
      items: [],
      page: 1,
      pageSize: 20,
      totalItems: 0,
      totalPages: 0,
    };
    const emptyProducts: PaginatedResponse<ProductListItem> = {
      items: [],
      page: 1,
      pageSize: 20,
      totalItems: 0,
      totalPages: 0,
    };
    const emptyConversations: PaginatedResponse<Conversation> = {
      items: [],
      page: 1,
      pageSize: 20,
      totalItems: 0,
      totalPages: 0,
    };
    const emptyTransactions: PaginatedResponse<Transaction> = {
      items: [],
      page: 1,
      pageSize: 20,
      totalItems: 0,
      totalPages: 0,
    };

    forkJoin({
      offers: this.offersApi.getMine(1, 50).pipe(catchError(() => of(emptyOffers))),
      favorites: this.favoritesApi.getFavorites(1, 1).pipe(catchError(() => of(emptyProducts))),
      conversations: this.conversationsApi
        .list(1, 50)
        .pipe(catchError(() => of(emptyConversations))),
      transactions: this.transactionsApi
        .list(1, 50)
        .pipe(catchError(() => of(emptyTransactions))),
    }).subscribe({
      next: ({ offers, favorites, conversations, transactions }) => {
        const userId = this.auth.currentUser()?.id;
        const activeOffers = offers.items.filter((o) => o.status === OfferStatus.Pending).length;
        const completedPurchases = transactions.items.filter(
          (t) =>
            t.status === TransactionStatus.Completed && (!userId || t.buyerId === userId)
        ).length;
        const unread = conversations.items.reduce((sum, c) => sum + (c.unreadCount || 0), 0);

        this.stats.set([
          { label: 'Active offers', value: String(activeOffers), link: '/profile/offers' },
          {
            label: 'Completed purchases',
            value: String(completedPurchases),
            link: '/profile',
          },
          { label: 'Favorites', value: String(favorites.totalItems), link: '/favorites' },
          { label: 'Unread messages', value: String(unread), link: '/messages' },
        ]);
        this.statsLoading.set(false);
      },
      error: () => this.statsLoading.set(false),
    });
  }
}
