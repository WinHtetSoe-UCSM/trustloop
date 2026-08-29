import { Component, OnDestroy, OnInit, inject, signal } from '@angular/core';
import { NgTemplateOutlet } from '@angular/common';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { Subject, debounceTime, distinctUntilChanged, takeUntil } from 'rxjs';
import { ProductCardComponent } from '../../../shared/components/product-card/product-card.component';
import { BadgeComponent } from '../../../shared/ui/badge/badge.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { EmptyStateComponent } from '../../../shared/ui/empty-state/empty-state.component';
import { InputComponent } from '../../../shared/ui/input/input.component';
import { ModalComponent } from '../../../shared/ui/modal/modal.component';
import { SelectComponent, SelectOption } from '../../../shared/ui/select/select.component';
import { SkeletonComponent } from '../../../shared/ui/skeleton/skeleton.component';
import { CategoryService } from '../../../core/services/category.service';
import { ProductService } from '../../../core/services/product.service';
import { Category } from '../../../core/models/category.model';
import {
  MYANMAR_LOCATIONS,
  PRODUCT_CONDITION_LABELS,
  ProductCondition,
  ProductListItem,
  ProductQueryParams,
  ProductSort,
} from '../../../core/models/product.model';

@Component({
  selector: 'app-product-list',
  standalone: true,
  imports: [
    NgTemplateOutlet,
    ReactiveFormsModule,
    LucideAngularModule,
    ProductCardComponent,
    BadgeComponent,
    ButtonComponent,
    EmptyStateComponent,
    InputComponent,
    ModalComponent,
    SelectComponent,
    SkeletonComponent,
  ],
  template: `
    <section class="tl-container py-8">
      <div class="mb-6 flex flex-col gap-4 md:flex-row md:items-end md:justify-between">
        <div>
          <app-badge variant="primary">Marketplace</app-badge>
          <h1 class="mt-2 font-display text-3xl font-bold text-charcoal">Browse products</h1>
          <p class="mt-2 text-slate-500">Find trusted deals across Myanmar.</p>
        </div>

        <div class="flex w-full flex-col gap-3 sm:flex-row md:w-auto md:items-center">
          <div class="relative min-w-0 flex-1 md:w-80">
            <lucide-icon
              name="search"
              [size]="18"
              class="pointer-events-none absolute left-3 top-1/2 -translate-y-1/2 text-slate-400"
            />
            <input
              type="search"
              class="w-full rounded-xl border border-slate-200 bg-white py-2.5 pl-10 pr-4 text-sm shadow-card placeholder:text-slate-400 focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
              placeholder="What are you looking for?"
              [value]="searchDraft()"
              (input)="onSearchInput($event)"
            />
          </div>

          <div class="flex gap-2">
            <button
              type="button"
              class="inline-flex items-center gap-2 rounded-xl border border-slate-200 bg-white px-4 py-2.5 text-sm font-medium text-charcoal shadow-card lg:hidden"
              (click)="filtersOpen.set(true)"
            >
              <lucide-icon name="sliders-horizontal" [size]="16" />
              Filters
            </button>

            <select
              class="rounded-xl border border-slate-200 bg-white px-3 py-2.5 text-sm text-charcoal shadow-card focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
              [value]="sort()"
              (change)="onSortChange($event)"
            >
              @for (opt of sortOptions; track opt.value) {
                <option [value]="opt.value">{{ opt.label }}</option>
              }
            </select>
          </div>
        </div>
      </div>

      <div class="grid gap-8 lg:grid-cols-[260px_1fr]">
        <aside class="hidden lg:block">
          <div class="sticky top-24 space-y-5 rounded-2xl bg-white p-5 shadow-card">
            <h2 class="font-display text-sm font-semibold uppercase tracking-wide text-slate-500">
              Filters
            </h2>
            <ng-container *ngTemplateOutlet="filtersForm" />
            <div class="flex gap-2 pt-2">
              <app-button type="button" [fullWidth]="true" (click)="applyFilters()">Apply</app-button>
              <app-button type="button" variant="ghost" (click)="clearFilters()">Clear</app-button>
            </div>
          </div>
        </aside>

        <div>
          @if (loading()) {
            <div class="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
              @for (_ of skeletonSlots; track $index) {
                <div class="overflow-hidden rounded-2xl bg-white shadow-card">
                  <app-skeleton height="h-40" rounded="lg" />
                  <div class="space-y-3 p-4">
                    <app-skeleton height="h-4" width="w-3/4" />
                    <app-skeleton height="h-4" width="w-1/2" />
                    <app-skeleton height="h-3" width="w-2/3" />
                  </div>
                </div>
              }
            </div>
          } @else if (error()) {
            <app-empty-state
              title="Couldn't load products"
              [description]="error()!"
              [hasAction]="true"
            >
              <app-button action type="button" (click)="loadProducts()">
                <lucide-icon name="refresh-cw" [size]="16" />
                Retry
              </app-button>
            </app-empty-state>
          } @else if (products().length === 0) {
            <app-empty-state
              title="No products found"
              description="Try adjusting your search or filters."
              [hasAction]="true"
            >
              <app-button action type="button" variant="secondary" (click)="clearFilters()">
                Clear filters
              </app-button>
            </app-empty-state>
          } @else {
            <p class="mb-4 text-sm text-slate-500">
              Showing {{ products().length }} of {{ totalItems() }} items
            </p>
            <div class="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
              @for (item of products(); track item.id) {
                <app-product-card [product]="item" />
              }
            </div>

            @if (totalPages() > 1) {
              <div class="mt-8 flex items-center justify-center gap-3">
                <app-button
                  type="button"
                  variant="secondary"
                  size="sm"
                  [disabled]="page() <= 1"
                  (click)="goToPage(page() - 1)"
                >
                  <lucide-icon name="chevron-left" [size]="16" />
                  Prev
                </app-button>
                <span class="text-sm text-slate-600">Page {{ page() }} of {{ totalPages() }}</span>
                <app-button
                  type="button"
                  variant="secondary"
                  size="sm"
                  [disabled]="page() >= totalPages()"
                  (click)="goToPage(page() + 1)"
                >
                  Next
                  <lucide-icon name="chevron-right" [size]="16" />
                </app-button>
              </div>
            }
          }
        </div>
      </div>
    </section>

    <app-modal [open]="filtersOpen()" title="Filters" (closed)="filtersOpen.set(false)">
      <div class="space-y-5">
        <ng-container *ngTemplateOutlet="filtersForm" />
        <div class="flex gap-2">
          <app-button type="button" [fullWidth]="true" (click)="applyFilters(); filtersOpen.set(false)">
            Apply filters
          </app-button>
          <app-button type="button" variant="ghost" (click)="clearFilters(); filtersOpen.set(false)">
            Clear
          </app-button>
        </div>
      </div>
    </app-modal>

    <ng-template #filtersForm>
      <form [formGroup]="filterForm" class="space-y-4">
        <app-select
          label="Category"
          formControlName="categoryId"
          placeholder="All categories"
          [options]="categoryOptions()"
        />
        <div class="grid grid-cols-2 gap-3">
          <app-input label="Min price" type="number" formControlName="minPrice" placeholder="0" />
          <app-input label="Max price" type="number" formControlName="maxPrice" placeholder="Any" />
        </div>
        <app-select
          label="Condition"
          formControlName="condition"
          placeholder="Any condition"
          [options]="conditionOptions"
        />
        <app-select
          label="Location"
          formControlName="location"
          placeholder="Any location"
          [options]="locationOptions"
        />
      </form>
    </ng-template>
  `,
})
export class ProductListComponent implements OnInit, OnDestroy {
  private readonly productsApi = inject(ProductService);
  private readonly categoriesApi = inject(CategoryService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly fb = inject(FormBuilder);
  private readonly destroy$ = new Subject<void>();
  private readonly search$ = new Subject<string>();

  readonly products = signal<ProductListItem[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);
  readonly page = signal(1);
  readonly totalPages = signal(1);
  readonly totalItems = signal(0);
  readonly sort = signal<ProductSort>('newest');
  readonly searchDraft = signal('');
  readonly filtersOpen = signal(false);
  readonly categoryOptions = signal<SelectOption[]>([]);
  readonly skeletonSlots = Array.from({ length: 6 });

  readonly sortOptions: SelectOption[] = [
    { label: 'Newest', value: 'newest' },
    { label: 'Price: Low to High', value: 'price_asc' },
    { label: 'Price: High to Low', value: 'price_desc' },
    { label: 'Most viewed', value: 'most_viewed' },
  ];

  readonly conditionOptions: SelectOption[] = [
    { label: PRODUCT_CONDITION_LABELS[ProductCondition.New], value: String(ProductCondition.New) },
    {
      label: PRODUCT_CONDITION_LABELS[ProductCondition.LikeNew],
      value: String(ProductCondition.LikeNew),
    },
    { label: PRODUCT_CONDITION_LABELS[ProductCondition.Good], value: String(ProductCondition.Good) },
    { label: PRODUCT_CONDITION_LABELS[ProductCondition.Fair], value: String(ProductCondition.Fair) },
    { label: PRODUCT_CONDITION_LABELS[ProductCondition.Poor], value: String(ProductCondition.Poor) },
  ];

  readonly locationOptions: SelectOption[] = MYANMAR_LOCATIONS.map((loc) => ({
    label: loc,
    value: loc,
  }));

  readonly filterForm = this.fb.nonNullable.group({
    categoryId: [''],
    minPrice: [''],
    maxPrice: [''],
    condition: [''],
    location: [''],
  });

  ngOnInit(): void {
    this.categoriesApi.getCategories().subscribe({
      next: (cats: Category[]) => {
        this.categoryOptions.set(
          cats.map((c) => ({ label: `${c.name} (${c.productCount})`, value: c.id }))
        );
      },
    });

    this.search$
      .pipe(debounceTime(350), distinctUntilChanged(), takeUntil(this.destroy$))
      .subscribe((term) => this.patchQuery({ search: term || null, page: '1' }));

    this.route.queryParamMap.pipe(takeUntil(this.destroy$)).subscribe((params) => {
      const search = params.get('search') ?? '';
      this.searchDraft.set(search);
      this.sort.set((params.get('sort') as ProductSort) || 'newest');
      this.page.set(Number(params.get('page') || '1') || 1);

      this.filterForm.patchValue(
        {
          categoryId: params.get('categoryId') ?? '',
          minPrice: params.get('minPrice') ?? '',
          maxPrice: params.get('maxPrice') ?? '',
          condition: params.get('condition') ?? '',
          location: params.get('location') ?? '',
        },
        { emitEvent: false }
      );

      this.loadProducts();
    });
  }

  ngOnDestroy(): void {
    this.destroy$.next();
    this.destroy$.complete();
  }

  onSearchInput(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.searchDraft.set(value);
    this.search$.next(value.trim());
  }

  onSortChange(event: Event): void {
    const value = (event.target as HTMLSelectElement).value as ProductSort;
    this.patchQuery({ sort: value, page: '1' });
  }

  applyFilters(): void {
    const raw = this.filterForm.getRawValue();
    this.patchQuery({
      categoryId: raw.categoryId || null,
      minPrice: raw.minPrice || null,
      maxPrice: raw.maxPrice || null,
      condition: raw.condition || null,
      location: raw.location || null,
      page: '1',
    });
  }

  clearFilters(): void {
    this.filterForm.reset({
      categoryId: '',
      minPrice: '',
      maxPrice: '',
      condition: '',
      location: '',
    });
    this.searchDraft.set('');
    this.patchQuery({
      search: null,
      categoryId: null,
      minPrice: null,
      maxPrice: null,
      condition: null,
      location: null,
      sort: 'newest',
      page: '1',
    });
  }

  goToPage(next: number): void {
    this.patchQuery({ page: String(next) });
  }

  loadProducts(): void {
    this.loading.set(true);
    this.error.set(null);

    const raw = this.filterForm.getRawValue();
    const query: ProductQueryParams = {
      search: this.searchDraft().trim() || undefined,
      categoryId: raw.categoryId || undefined,
      location: raw.location || undefined,
      minPrice: raw.minPrice ? Number(raw.minPrice) : undefined,
      maxPrice: raw.maxPrice ? Number(raw.maxPrice) : undefined,
      condition: raw.condition !== '' ? (Number(raw.condition) as ProductCondition) : undefined,
      sort: this.sort(),
      page: this.page(),
      pageSize: 12,
    };

    this.productsApi.getProducts(query).subscribe({
      next: (res) => {
        this.products.set(res.items);
        this.page.set(res.page);
        this.totalPages.set(res.totalPages);
        this.totalItems.set(res.totalItems);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err?.error?.message ?? 'Something went wrong while loading products.');
        this.loading.set(false);
      },
    });
  }

  private patchQuery(updates: Record<string, string | null>): void {
    const current = { ...this.route.snapshot.queryParams };
    for (const [key, value] of Object.entries(updates)) {
      if (value === null || value === '' || value === undefined) {
        delete current[key];
      } else {
        current[key] = value;
      }
    }
    this.router.navigate([], {
      relativeTo: this.route,
      queryParams: current,
      replaceUrl: true,
    });
  }
}
