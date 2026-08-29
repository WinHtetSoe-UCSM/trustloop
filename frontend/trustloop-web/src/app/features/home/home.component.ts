import { Component, OnInit, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { ButtonComponent } from '../../shared/ui/button/button.component';
import { BadgeComponent } from '../../shared/ui/badge/badge.component';
import { EmptyStateComponent } from '../../shared/ui/empty-state/empty-state.component';
import { SkeletonComponent } from '../../shared/ui/skeleton/skeleton.component';
import { ProductCardComponent } from '../../shared/components/product-card/product-card.component';
import { RecommendationSectionComponent } from '../../shared/components/recommendation-section/recommendation-section.component';
import { ProductService } from '../../core/services/product.service';
import { AiService } from '../../core/services/ai.service';
import { ProductListItem } from '../../core/models/product.model';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [
    FormsModule,
    RouterLink,
    LucideAngularModule,
    ButtonComponent,
    BadgeComponent,
    EmptyStateComponent,
    SkeletonComponent,
    ProductCardComponent,
    RecommendationSectionComponent,
  ],
  template: `
    <section class="tl-container py-10 md:py-16">
      <div class="mx-auto max-w-3xl text-center">
        <app-badge variant="primary">AI-powered second-hand marketplace</app-badge>
        <h1 class="mt-4 font-display text-4xl font-bold tracking-tight text-charcoal md:text-5xl">
          Buy Better.<br class="hidden sm:block" />
          Sell Smarter.<br class="hidden sm:block" />
          Trade with Confidence.
        </h1>
        <p class="mt-4 text-lg text-slate-600">
          TrustLoop helps Myanmar buyers and sellers find fair prices, spot risk, and trade with clearer
          trust signals — built for real people.
        </p>

        <form class="mt-8 flex gap-2 text-left" (ngSubmit)="runNaturalSearch()">
          <label class="sr-only" for="home-nl-search">Search naturally</label>
          <div class="relative flex-1">
            <lucide-icon
              name="search"
              [size]="18"
              class="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-slate-400"
            />
            <input
              id="home-nl-search"
              name="nlQuery"
              [(ngModel)]="nlQuery"
              placeholder="Search naturally..."
              class="w-full rounded-xl border border-slate-200 bg-white py-3 pl-10 pr-4 text-sm shadow-card placeholder:text-slate-400 focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
            />
          </div>
          <app-button type="submit" [disabled]="searching()">Search</app-button>
        </form>
        <p class="mt-2 text-left text-xs text-slate-500 sm:text-center">
          Try: laptop for programming under 800k · ၁၀ သိန်းအောက် gaming laptop
        </p>

        <div class="mt-6 flex flex-col items-center justify-center gap-3 sm:flex-row">
          <a routerLink="/products">
            <app-button size="lg">Find Something</app-button>
          </a>
          <a routerLink="/sell">
            <app-button size="lg" variant="secondary">Sell an Item</app-button>
          </a>
          <a routerLink="/ai/assistant">
            <app-button size="lg" variant="ghost">Ask AI</app-button>
          </a>
        </div>
      </div>

      <div class="mx-auto mt-14 max-w-3xl rounded-2xl border border-slate-200 bg-white p-6 shadow-card md:p-8">
        <h2 class="font-display text-xl font-semibold text-charcoal">Buying second-hand can be risky</h2>
        <p class="mt-2 text-sm text-slate-600">Common questions TrustLoop is built to answer:</p>
        <ul class="mt-4 grid gap-2 text-sm text-slate-700 sm:grid-cols-2">
          <li>How do I know the price is fair?</li>
          <li>Can I trust the seller?</li>
          <li>What should I ask?</li>
          <li>Is this listing suspicious?</li>
        </ul>
        <p class="mt-4 text-sm text-slate-600">
          Use AI price estimates, seller trust scores, listing risk checks, and in-app messaging to trade with
          more confidence — without pretending any score guarantees safety.
        </p>
      </div>

      @if (nlResults().length > 0) {
        <div class="mt-12">
          <h2 class="font-display text-2xl font-semibold text-charcoal">Search results</h2>
          @if (nlExplanation()) {
            <p class="mt-1 text-sm text-slate-500">{{ nlExplanation() }}</p>
          }
          <div class="mt-6 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            @for (item of nlResults(); track item.id) {
              <app-product-card [product]="item" />
            }
          </div>
        </div>
      }

      <app-recommendation-section />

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

      <div class="mt-16 rounded-2xl bg-primary/5 px-6 py-10 text-center">
        <h2 class="font-display text-2xl font-semibold text-charcoal">Sell Smarter with AI</h2>
        <p class="mx-auto mt-2 max-w-xl text-slate-600">
          Improve listing copy, check quality, and estimate a fair price before you publish.
        </p>
        <div class="mt-6 flex flex-wrap items-center justify-center gap-3">
          <a routerLink="/sell">
            <app-button>Create Listing</app-button>
          </a>
          <a routerLink="/ai/price-estimator">
            <app-button variant="secondary">Price Estimator</app-button>
          </a>
        </div>
      </div>
    </section>
  `,
})
export class HomeComponent implements OnInit {
  private readonly productsApi = inject(ProductService);
  private readonly ai = inject(AiService);
  private readonly router = inject(Router);

  readonly featured = signal<ProductListItem[]>([]);
  readonly loading = signal(true);
  readonly searching = signal(false);
  readonly nlResults = signal<ProductListItem[]>([]);
  readonly nlExplanation = signal<string | null>(null);
  nlQuery = '';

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

  runNaturalSearch(): void {
    const q = this.nlQuery.trim();
    if (!q) return;
    this.searching.set(true);
    this.ai.searchIntent(q).subscribe({
      next: (res) => {
        this.searching.set(false);
        this.nlResults.set(res.products);
        this.nlExplanation.set(res.explanation ?? null);
        if (res.products.length === 0) {
          const params: Record<string, string> = {};
          if (res.filters.searchText) params['search'] = res.filters.searchText;
          if (res.filters.categoryId) params['categoryId'] = res.filters.categoryId;
          if (res.filters.maxPrice != null) params['maxPrice'] = String(res.filters.maxPrice);
          this.router.navigate(['/products'], { queryParams: params });
        }
      },
      error: () => {
        this.searching.set(false);
        this.router.navigate(['/products'], { queryParams: { search: q } });
      },
    });
  }
}
