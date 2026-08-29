import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../ui/button/button.component';
import { ProductCardComponent } from '../product-card/product-card.component';
import { SkeletonComponent } from '../../ui/skeleton/skeleton.component';
import { AiService } from '../../../core/services/ai.service';
import { CategoryService } from '../../../core/services/category.service';
import { RecommendedProduct } from '../../../core/models/ai.model';
import { Category } from '../../../core/models/category.model';

const PREF_KEY = 'trustloop_pref_categories';

@Component({
  selector: 'app-recommendation-section',
  standalone: true,
  imports: [RouterLink, ButtonComponent, ProductCardComponent, SkeletonComponent],
  template: `
    <section class="mt-16">
      <div class="mb-6 flex items-end justify-between gap-4">
        <div>
          <h2 class="font-display text-2xl font-semibold text-charcoal">Recommended for You</h2>
          <p class="mt-1 text-sm text-slate-500">{{ summary() }}</p>
        </div>
        <a routerLink="/ai/assistant" class="hidden text-sm font-medium text-primary hover:underline sm:inline">
          Ask AI
        </a>
      </div>

      @if (coldStart()) {
        <div class="mb-6 rounded-2xl border border-dashed border-slate-300 bg-white p-5">
          <p class="font-medium text-charcoal">New to TrustLoop?</p>
          <p class="mt-1 text-sm text-slate-500">Choose categories you're interested in.</p>
          <div class="mt-4 flex flex-wrap gap-2">
            @for (cat of categories(); track cat.id) {
              <button
                type="button"
                class="rounded-full px-3 py-1.5 text-sm"
                [class.bg-primary]="selected().has(cat.id)"
                [class.text-white]="selected().has(cat.id)"
                [class.bg-slate-100]="!selected().has(cat.id)"
                [class.text-slate-700]="!selected().has(cat.id)"
                (click)="toggle(cat.id)"
              >
                {{ cat.name }}
              </button>
            }
          </div>
          <div class="mt-4">
            <app-button type="button" size="sm" (click)="savePreferences()">Save preferences</app-button>
          </div>
        </div>
      }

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
      } @else {
        <div class="grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          @for (item of items(); track item.product.id) {
            <div>
              <app-product-card [product]="item.product" />
              @if (item.reason) {
                <p class="mt-2 px-1 text-xs text-slate-500">Why this? {{ item.reason }}</p>
              }
            </div>
          }
        </div>
      }
    </section>
  `,
})
export class RecommendationSectionComponent implements OnInit {
  private readonly ai = inject(AiService);
  private readonly categoriesApi = inject(CategoryService);

  loading = signal(true);
  items = signal<RecommendedProduct[]>([]);
  summary = signal('Based on your recent activity');
  coldStart = signal(false);
  categories = signal<Category[]>([]);
  selected = signal(new Set<string>());

  ngOnInit(): void {
    this.categoriesApi.getCategories().subscribe({
      next: (cats) => this.categories.set(cats.slice(0, 8)),
      error: () => undefined,
    });
    this.load();
  }

  load(): void {
    this.loading.set(true);
    const prefs = this.readPrefs();
    this.ai.getRecommendations(prefs).subscribe({
      next: (res) => {
        this.loading.set(false);
        this.items.set(res.items);
        this.summary.set(res.summary || 'Based on your recent activity');
        this.coldStart.set(res.coldStart && prefs.length === 0);
      },
      error: () => {
        this.loading.set(false);
        this.items.set([]);
      },
    });
  }

  toggle(id: string): void {
    const next = new Set(this.selected());
    if (next.has(id)) next.delete(id);
    else next.add(id);
    this.selected.set(next);
  }

  savePreferences(): void {
    const ids = [...this.selected()];
    localStorage.setItem(PREF_KEY, JSON.stringify(ids));
    this.coldStart.set(false);
    this.load();
  }

  private readPrefs(): string[] {
    try {
      const raw = localStorage.getItem(PREF_KEY);
      if (!raw) return [];
      const parsed = JSON.parse(raw);
      return Array.isArray(parsed) ? parsed.filter((x) => typeof x === 'string') : [];
    } catch {
      return [];
    }
  }
}
