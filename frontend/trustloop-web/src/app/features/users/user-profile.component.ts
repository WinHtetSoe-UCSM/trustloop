import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { AvatarComponent } from '../../shared/ui/avatar/avatar.component';
import { SkeletonComponent } from '../../shared/ui/skeleton/skeleton.component';
import { EmptyStateComponent } from '../../shared/ui/empty-state/empty-state.component';
import { ProductCardComponent } from '../../shared/components/product-card/product-card.component';
import { TrustScoreComponent } from '../../shared/components/trust-score/trust-score.component';
import { ReviewListComponent } from '../../shared/components/review-list/review-list.component';
import { UserProfileService } from '../../core/services/user-profile.service';
import { ProductService } from '../../core/services/product.service';
import { ReviewService } from '../../core/services/review.service';
import { SellerProfile } from '../../core/models/seller-profile.model';
import { ProductListItem } from '../../core/models/product.model';
import { Review } from '../../core/models/review.model';
import { resolveMediaUrl } from '../../core/utils/media-url';

@Component({
  selector: 'app-user-profile',
  standalone: true,
  imports: [
    DatePipe,
    DecimalPipe,
    RouterLink,
    LucideAngularModule,
    AvatarComponent,
    SkeletonComponent,
    EmptyStateComponent,
    ProductCardComponent,
    TrustScoreComponent,
    ReviewListComponent,
  ],
  template: `
    <section class="tl-container py-8">
      @if (loading()) {
        <div class="space-y-4">
          <app-skeleton height="h-20" width="w-1/2" />
          <app-skeleton height="h-32" />
        </div>
      } @else if (error()) {
        <app-empty-state title="User not found" [description]="error()!" [hasAction]="true">
          <a action routerLink="/products">Browse products</a>
        </app-empty-state>
      } @else {
        @if (profile(); as p) {
        <div class="rounded-2xl bg-white p-6 shadow-card">
          <div class="flex flex-wrap items-start gap-4">
            <app-avatar [name]="p.name" [src]="media(p.profileImage)" size="lg" />
            <div class="min-w-0 flex-1">
              <h1 class="font-display text-3xl font-bold text-charcoal">{{ p.name }}</h1>
              @if (p.location) {
                <p class="mt-1 inline-flex items-center gap-1 text-sm text-slate-500">
                  <lucide-icon name="map-pin" [size]="14" />
                  {{ p.location }}
                </p>
              }
              @if (p.bio) {
                <p class="mt-3 text-slate-600">{{ p.bio }}</p>
              }
              <p class="mt-2 text-xs text-slate-400">
                Member since {{ p.memberSince | date: 'mediumDate' }}
                · {{ p.listingsCount }} listings
                · {{ p.responseRateEstimate | number: '1.0-0' }}% response rate
              </p>
              <div class="mt-4">
                <app-trust-score
                  [score]="p.trustScore"
                  [averageRating]="p.averageRating"
                  [reviewCount]="p.reviewCount"
                  [completedTransactions]="p.completedTransactionCount"
                  [isVerified]="p.isVerified"
                />
              </div>

              @if (p.trustExplanation; as te) {
                <details class="mt-5 rounded-xl border border-slate-200 bg-slate-50 p-4">
                  <summary class="cursor-pointer font-medium text-charcoal">Why this score?</summary>
                  <p class="mt-3 text-sm text-slate-600">{{ te.summary }}</p>
                  <ul class="mt-3 space-y-2">
                    @for (f of te.factors; track f.key) {
                      <li class="flex items-start gap-2 text-sm text-slate-700">
                        <span [class]="f.positive ? 'text-emerald-600' : 'text-slate-400'">
                          {{ f.positive ? '✓' : '·' }}
                        </span>
                        <span>
                          <span class="font-medium">{{ f.label }}</span>
                          <span class="text-slate-500"> — {{ f.detail }}</span>
                        </span>
                      </li>
                    }
                  </ul>
                  <p class="mt-3 text-xs text-slate-500">
                    {{
                      te.disclaimer ||
                        'Trust scores are informational only. They do not guarantee that a seller is safe. Always verify items independently.'
                    }}
                  </p>
                </details>
              }
            </div>
          </div>
        </div>

        <div class="mt-10">
          <h2 class="font-display text-xl font-semibold text-charcoal">Listings</h2>
          @if (listingsLoading()) {
            <div class="mt-4 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
              @for (_ of [1, 2, 3]; track $index) {
                <app-skeleton height="h-56" rounded="lg" />
              }
            </div>
          } @else if (listings().length === 0) {
            <p class="mt-4 text-sm text-slate-500">No active listings.</p>
          } @else {
            <div class="mt-4 grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
              @for (item of listings(); track item.id) {
                <app-product-card [product]="item" />
              }
            </div>
          }
        </div>

        <div class="mt-10">
          <h2 class="font-display text-xl font-semibold text-charcoal">Reviews</h2>
          <div class="mt-4">
            <app-review-list [reviews]="reviews()" />
          </div>
        </div>
        }
      }
    </section>
  `,
})
export class UserProfileComponent implements OnInit {
  private readonly route = inject(ActivatedRoute);
  private readonly profiles = inject(UserProfileService);
  private readonly productsApi = inject(ProductService);
  private readonly reviewsApi = inject(ReviewService);

  readonly profile = signal<SellerProfile | null>(null);
  readonly listings = signal<ProductListItem[]>([]);
  readonly reviews = signal<Review[]>([]);
  readonly loading = signal(true);
  readonly listingsLoading = signal(true);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      const id = params.get('id');
      if (id) {
        this.load(id);
      }
    });
  }

  media(url: string | null | undefined): string {
    return resolveMediaUrl(url);
  }

  private load(id: string): void {
    this.loading.set(true);
    this.error.set(null);
    this.profile.set(null);

    this.profiles.getPublicProfile(id).subscribe({
      next: (p) => {
        this.profile.set(p);
        this.loading.set(false);
        this.reviews.set(p.reviewsPreview ?? []);
        this.loadListings(id);
        this.loadReviews(id);
      },
      error: (err) => {
        this.error.set(err?.error?.message ?? 'User not found.');
        this.loading.set(false);
      },
    });
  }

  private loadListings(sellerId: string): void {
    this.listingsLoading.set(true);
    this.productsApi.getProducts({ sellerId, pageSize: 24, sort: 'newest' }).subscribe({
      next: (res) => {
        this.listings.set(res.items);
        this.listingsLoading.set(false);
      },
      error: () => {
        this.listings.set([]);
        this.listingsLoading.set(false);
      },
    });
  }

  private loadReviews(userId: string): void {
    this.reviewsApi.getForUser(userId, 1, 20).subscribe({
      next: (res) => this.reviews.set(res.items),
      error: () => {
        /* keep preview */
      },
    });
  }
}
