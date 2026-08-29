import { Component, OnInit, ViewChild, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { AvatarComponent } from '../../../shared/ui/avatar/avatar.component';
import { BadgeComponent } from '../../../shared/ui/badge/badge.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { EmptyStateComponent } from '../../../shared/ui/empty-state/empty-state.component';
import { SkeletonComponent } from '../../../shared/ui/skeleton/skeleton.component';
import { ProductCardComponent } from '../../../shared/components/product-card/product-card.component';
import { OfferModalComponent } from '../../../shared/components/offer-modal/offer-modal.component';
import { ReportModalComponent } from '../../../shared/components/report-modal/report-modal.component';
import { OfferCardComponent } from '../../../shared/components/offer-card/offer-card.component';
import { ReviewListComponent } from '../../../shared/components/review-list/review-list.component';
import { RiskAnalysisComponent } from '../../../shared/components/risk-analysis/risk-analysis.component';
import { AuthService } from '../../../core/services/auth.service';
import { FavoriteService } from '../../../core/services/favorite.service';
import { ProductService } from '../../../core/services/product.service';
import { OfferService } from '../../../core/services/offer.service';
import { ConversationService } from '../../../core/services/conversation.service';
import { ReportService } from '../../../core/services/report.service';
import { ReviewService } from '../../../core/services/review.service';
import { ToastService } from '../../../core/services/toast.service';
import {
  PRODUCT_CONDITION_LABELS,
  ProductDetail,
  ProductListItem,
  ProductStatus,
} from '../../../core/models/product.model';
import { Offer } from '../../../core/models/offer.model';
import { Review } from '../../../core/models/review.model';
import { formatMmk } from '../../../core/utils/format-mmk';
import { resolveMediaUrl } from '../../../core/utils/media-url';

@Component({
  selector: 'app-product-detail',
  standalone: true,
  imports: [
    RouterLink,
    DecimalPipe,
    LucideAngularModule,
    AvatarComponent,
    BadgeComponent,
    ButtonComponent,
    EmptyStateComponent,
    SkeletonComponent,
    ProductCardComponent,
    OfferModalComponent,
    ReportModalComponent,
    OfferCardComponent,
    ReviewListComponent,
    RiskAnalysisComponent,
  ],
  template: `
    <section class="tl-container py-8">
      <a routerLink="/products" class="mb-6 inline-flex items-center gap-1 text-sm text-primary hover:underline">
        <lucide-icon name="chevron-left" [size]="16" />
        Back to products
      </a>

      @if (loading()) {
        <div class="grid gap-8 lg:grid-cols-2">
          <div class="space-y-3">
            <app-skeleton height="h-80" rounded="lg" />
            <div class="flex gap-2">
              <app-skeleton height="h-16" width="w-16" rounded="md" />
              <app-skeleton height="h-16" width="w-16" rounded="md" />
              <app-skeleton height="h-16" width="w-16" rounded="md" />
            </div>
          </div>
          <div class="space-y-4">
            <app-skeleton height="h-8" width="w-3/4" />
            <app-skeleton height="h-6" width="w-1/3" />
            <app-skeleton height="h-24" />
            <app-skeleton height="h-12" />
          </div>
        </div>
      } @else if (error()) {
        <app-empty-state title="Product unavailable" [description]="error()!" [hasAction]="true">
          <a action routerLink="/products">
            <app-button type="button">Browse products</app-button>
          </a>
        </app-empty-state>
      } @else {
        @if (product(); as p) {
          <div class="grid gap-8 lg:grid-cols-2">
            <div>
              <div class="overflow-hidden rounded-2xl bg-slate-100 shadow-card">
                @if (activeImageUrl()) {
                  <img
                    [src]="activeImageUrl()"
                    [alt]="p.title"
                    class="aspect-square w-full object-cover"
                  />
                } @else {
                  <div class="flex aspect-square items-center justify-center text-slate-300">
                    <lucide-icon name="image" [size]="48" />
                  </div>
                }
              </div>

              @if (p.images.length > 1) {
                <div class="mt-3 flex gap-2 overflow-x-auto pb-1">
                  @for (img of p.images; track img.id) {
                    <button
                      type="button"
                      class="h-16 w-16 shrink-0 overflow-hidden rounded-xl border-2 transition"
                      [class.border-primary]="activeImageId() === img.id"
                      [class.border-transparent]="activeImageId() !== img.id"
                      (click)="activeImageId.set(img.id)"
                    >
                      <img
                        [src]="media(img.imageUrl)"
                        [alt]="p.title"
                        class="h-full w-full object-cover"
                      />
                    </button>
                  }
                </div>
              }
            </div>

            <div>
              <div class="flex flex-wrap items-start justify-between gap-3">
                <div>
                  <app-badge variant="primary">{{ p.category.name }}</app-badge>
                  <h1 class="mt-3 font-display text-3xl font-bold text-charcoal">{{ p.title }}</h1>
                  <p class="mt-2 text-2xl font-semibold text-primary">{{ formatPrice(p.price) }}</p>
                </div>
                @if (p.isOwner) {
                  <a [routerLink]="['/sell/edit', p.id]">
                    <app-button variant="secondary" size="sm">
                      <lucide-icon name="pencil" [size]="14" />
                      Edit
                    </app-button>
                  </a>
                }
              </div>

              <div class="mt-4 flex flex-wrap gap-2 text-sm text-slate-600">
                <app-badge variant="default">{{ conditionLabel(p.condition) }}</app-badge>
                @if (p.brand) {
                  <span class="rounded-full bg-slate-100 px-2.5 py-0.5">{{ p.brand }}</span>
                }
                @if (p.model) {
                  <span class="rounded-full bg-slate-100 px-2.5 py-0.5">{{ p.model }}</span>
                }
                @if (p.location) {
                  <span class="inline-flex items-center gap-1 rounded-full bg-slate-100 px-2.5 py-0.5">
                    <lucide-icon name="map-pin" [size]="12" />
                    {{ p.location }}
                  </span>
                }
              </div>

              <p class="mt-6 whitespace-pre-wrap text-slate-600">{{ p.description }}</p>

              <a
                [routerLink]="['/users', p.seller.id]"
                class="mt-8 flex items-center gap-3 rounded-2xl bg-white p-4 shadow-card transition hover:shadow-elevated"
              >
                <app-avatar
                  [name]="p.seller.name"
                  [src]="media(p.seller.profileImage) || ''"
                  size="lg"
                />
                <div class="min-w-0 flex-1">
                  <p class="font-semibold text-charcoal">{{ p.seller.name }}</p>
                  <p class="inline-flex items-center gap-1 text-sm text-primary">
                    <lucide-icon name="shield" [size]="14" />
                    Trust score {{ p.seller.trustScore | number: '1.0-1' }}
                    @if (p.seller.isVerified) {
                      <app-badge variant="success">Verified</app-badge>
                    }
                  </p>
                </div>
              </a>

              <div class="mt-6 flex flex-wrap gap-3">
                <app-button type="button" variant="secondary" (click)="toggleFavorite()">
                  <lucide-icon
                    name="heart"
                    [size]="16"
                    [class]="favorited() ? 'fill-red-500 text-red-500' : ''"
                  />
                  {{ favorited() ? 'Saved' : 'Favorite' }}
                </app-button>

                @if (!p.isOwner) {
                  <app-button
                    type="button"
                    [disabled]="p.status !== ProductStatus.Active || actionBusy()"
                    (click)="openOffer()"
                  >
                    Make Offer
                  </app-button>
                  <app-button
                    type="button"
                    variant="ghost"
                    [disabled]="actionBusy()"
                    (click)="startChat()"
                  >
                    <lucide-icon name="message-circle" [size]="16" />
                    Chat with Seller
                  </app-button>
                  <button
                    type="button"
                    class="inline-flex items-center gap-1 text-sm text-slate-400 hover:text-slate-600"
                    (click)="openReport()"
                  >
                    <lucide-icon name="flag" [size]="14" />
                    Report
                  </button>
                }
              </div>

              <div class="mt-6 rounded-2xl border border-slate-200 bg-white p-4">
                <h2 class="font-display text-sm font-semibold text-charcoal">Buyer safety tips</h2>
                <ul class="mt-3 space-y-2 text-sm text-slate-600">
                  <li>Inspect the item before payment.</li>
                  <li>Meet in a safe/public location.</li>
                  <li>Keep communication on TrustLoop.</li>
                  <li>Never share passwords or OTPs.</li>
                  <li>Do not send money before verifying the item.</li>
                </ul>
              </div>

              <div class="mt-8 rounded-2xl border border-slate-200 bg-slate-50 p-4">
                <h2 class="font-display text-lg font-semibold text-charcoal">Ask AI about this item</h2>
                <div class="mt-3 flex flex-wrap gap-2">
                  @for (q of aiPrompts; track q) {
                    <a
                      [routerLink]="['/ai/assistant']"
                      [queryParams]="{ productId: p.id, prompt: q }"
                      class="rounded-full border border-slate-200 bg-white px-3 py-1.5 text-xs font-medium text-slate-700 hover:border-primary hover:text-primary"
                    >
                      {{ q }}
                    </a>
                  }
                </div>
              </div>
            </div>
          </div>

          <div class="mt-10">
            <app-risk-analysis [productId]="p.id" />
          </div>

          @if (offerHistory().length > 0) {
            <div class="mt-14">
              <h2 class="font-display text-xl font-semibold text-charcoal">Offer history</h2>
              <div class="mt-4 grid gap-4 lg:grid-cols-2">
                @for (offer of offerHistory(); track offer.id) {
                  <app-offer-card [offer]="offer" [perspective]="offerPerspective(offer)" />
                }
              </div>
            </div>
          }

          @if (reviews().length > 0) {
            <div class="mt-14">
              <h2 class="font-display text-xl font-semibold text-charcoal">Reviews</h2>
              <div class="mt-4">
                <app-review-list [reviews]="reviews()" />
              </div>
            </div>
          }

          @if (similar().length > 0) {
            <div class="mt-14">
              <h2 class="font-display text-xl font-semibold text-charcoal">Similar products</h2>
              <div class="mt-4 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
                @for (item of similar(); track item.id) {
                  <app-product-card [product]="item" />
                }
              </div>
            </div>
          }
        }
      }

      <app-offer-modal
        #offerModal
        [open]="offerOpen()"
        [listedPrice]="product()?.price ?? 0"
        (closed)="offerOpen.set(false)"
        (submitted)="submitOffer($event)"
      />

      <app-report-modal
        #reportModal
        [open]="reportOpen()"
        [productId]="product()?.id ?? null"
        [reportedUserId]="product()?.seller?.id ?? null"
        (closed)="reportOpen.set(false)"
        (submitted)="submitReport($event)"
      />
    </section>
  `,
})
export class ProductDetailComponent implements OnInit {
  @ViewChild('offerModal') offerModal?: OfferModalComponent;
  @ViewChild('reportModal') reportModal?: ReportModalComponent;

  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly productsApi = inject(ProductService);
  private readonly favorites = inject(FavoriteService);
  private readonly offersApi = inject(OfferService);
  private readonly conversationsApi = inject(ConversationService);
  private readonly reportsApi = inject(ReportService);
  private readonly reviewsApi = inject(ReviewService);
  private readonly auth = inject(AuthService);
  readonly toast = inject(ToastService);

  readonly ProductStatus = ProductStatus;
  readonly aiPrompts = [
    'Is this a good deal?',
    'Is this laptop good for programming?',
    'What should I check before buying?',
    'Compare this with similar listings.',
    'ဒီဈေးက တန်လား?',
  ];

  readonly product = signal<ProductDetail | null>(null);
  readonly similar = signal<ProductListItem[]>([]);
  readonly offerHistory = signal<Offer[]>([]);
  readonly reviews = signal<Review[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly favorited = signal(false);
  readonly activeImageId = signal<string | null>(null);
  readonly offerOpen = signal(false);
  readonly reportOpen = signal(false);
  readonly actionBusy = signal(false);

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      const id = params.get('id');
      if (id) {
        this.load(id);
      }
    });
  }

  activeImageUrl(): string {
    const p = this.product();
    if (!p) {
      return '';
    }
    const selected = p.images.find((i) => i.id === this.activeImageId());
    return this.media(selected?.imageUrl ?? p.images[0]?.imageUrl);
  }

  media(url: string | null | undefined): string {
    return resolveMediaUrl(url);
  }

  formatPrice(price: number): string {
    return formatMmk(price);
  }

  conditionLabel(condition: number): string {
    return PRODUCT_CONDITION_LABELS[condition as keyof typeof PRODUCT_CONDITION_LABELS] ?? 'Unknown';
  }

  offerPerspective(offer: Offer): 'sent' | 'received' {
    const uid = this.auth.currentUser()?.id;
    return uid && offer.sellerId === uid ? 'received' : 'sent';
  }

  requireAuth(): boolean {
    if (!this.auth.isAuthenticated()) {
      this.router.navigate(['/login'], {
        queryParams: { returnUrl: this.router.url },
      });
      return false;
    }
    return true;
  }

  openOffer(): void {
    if (!this.requireAuth()) {
      return;
    }
    this.offerOpen.set(true);
  }

  openReport(): void {
    if (!this.requireAuth()) {
      return;
    }
    this.reportOpen.set(true);
  }

  startChat(): void {
    if (!this.requireAuth()) {
      return;
    }
    const p = this.product();
    if (!p) {
      return;
    }
    this.actionBusy.set(true);
    this.conversationsApi.getOrCreate({ productId: p.id }).subscribe({
      next: (c) => {
        this.actionBusy.set(false);
        this.router.navigate(['/messages'], { queryParams: { id: c.id } });
      },
      error: (err) => {
        this.actionBusy.set(false);
        this.toast.error(err?.error?.message ?? 'Could not start chat.');
      },
    });
  }

  submitOffer(payload: { amount: number; message: string }): void {
    const p = this.product();
    if (!p) {
      return;
    }
    this.offersApi
      .create({
        productId: p.id,
        amount: payload.amount,
        message: payload.message || null,
      })
      .subscribe({
        next: () => {
          this.offerOpen.set(false);
          this.toast.success('Offer sent.');
          this.loadOfferHistory(p.id);
        },
        error: (err) => {
          this.offerModal?.resetSubmitting();
          this.toast.error(err?.error?.message ?? 'Could not send offer.');
        },
      });
  }

  submitReport(payload: {
    productId: string | null;
    reportedUserId: string | null;
    reason: number;
    description: string;
  }): void {
    this.reportsApi
      .create({
        productId: payload.productId,
        reportedUserId: payload.reportedUserId,
        reason: payload.reason,
        description: payload.description || null,
      })
      .subscribe({
        next: () => {
          this.reportOpen.set(false);
          this.toast.success('Report submitted. Thank you.');
        },
        error: (err) => {
          this.reportModal?.resetSubmitting();
          this.toast.error(err?.error?.message ?? 'Could not submit report.');
        },
      });
  }

  toggleFavorite(): void {
    if (!this.requireAuth()) {
      return;
    }

    const p = this.product();
    if (!p) {
      return;
    }

    const previous = this.favorited();
    const next = !previous;
    this.favorited.set(next);

    const req$ = next
      ? this.favorites.addFavorite(p.id)
      : this.favorites.removeFavorite(p.id);

    req$.subscribe({
      next: () => {
        p.isFavorite = next;
      },
      error: () => {
        this.favorited.set(previous);
        this.toast.error(next ? 'Could not save favorite.' : 'Could not remove favorite.');
      },
    });
  }

  private load(id: string): void {
    this.loading.set(true);
    this.error.set(null);
    this.product.set(null);
    this.similar.set([]);
    this.offerHistory.set([]);
    this.reviews.set([]);

    this.productsApi.getProduct(id).subscribe({
      next: (detail) => {
        this.product.set(detail);
        this.favorited.set(detail.isFavorite);
        this.activeImageId.set(detail.images[0]?.id ?? null);
        this.loading.set(false);

        this.productsApi
          .getProducts({ categoryId: detail.category.id, pageSize: 4, sort: 'newest' })
          .subscribe({
            next: (res) => {
              this.similar.set(res.items.filter((i) => i.id !== detail.id).slice(0, 4));
            },
          });

        this.reviewsApi.getForProduct(id, 1, 10).subscribe({
          next: (res) => this.reviews.set(res.items),
        });

        if (this.auth.isAuthenticated()) {
          this.loadOfferHistory(id);
        }
      },
      error: (err) => {
        this.error.set(err?.error?.message ?? 'This product could not be found.');
        this.loading.set(false);
      },
    });
  }

  private loadOfferHistory(productId: string): void {
    this.offersApi.getProductHistory(productId).subscribe({
      next: (items) => this.offerHistory.set(items),
      error: () => this.offerHistory.set([]),
    });
  }
}
