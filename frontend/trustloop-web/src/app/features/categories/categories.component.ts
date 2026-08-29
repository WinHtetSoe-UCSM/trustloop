import { Component, OnInit, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { CardComponent } from '../../shared/ui/card/card.component';
import { EmptyStateComponent } from '../../shared/ui/empty-state/empty-state.component';
import { SkeletonComponent } from '../../shared/ui/skeleton/skeleton.component';
import { ButtonComponent } from '../../shared/ui/button/button.component';
import { CategoryService } from '../../core/services/category.service';
import { Category } from '../../core/models/category.model';

@Component({
  selector: 'app-categories',
  standalone: true,
  imports: [RouterLink, CardComponent, EmptyStateComponent, SkeletonComponent, ButtonComponent],
  template: `
    <section class="tl-container py-8">
      <h1 class="font-display text-3xl font-bold text-charcoal">Categories</h1>
      <p class="mt-2 text-slate-500">Browse TrustLoop by category.</p>

      @if (loading()) {
        <div class="mt-8 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          @for (_ of [1, 2, 3, 4, 5, 6, 7, 8]; track $index) {
            <app-skeleton height="h-28" rounded="lg" />
          }
        </div>
      } @else if (error()) {
        <app-empty-state
          class="mt-8 block"
          title="Couldn't load categories"
          [description]="error()!"
          [hasAction]="true"
        >
          <app-button action type="button" (click)="load()">Retry</app-button>
        </app-empty-state>
      } @else if (categories().length === 0) {
        <app-empty-state
          class="mt-8 block"
          title="No categories"
          description="Categories will appear once the catalog is ready."
        />
      } @else {
        <div class="mt-8 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
          @for (cat of categories(); track cat.id) {
            <a [routerLink]="['/products']" [queryParams]="{ categoryId: cat.id }" class="block">
              <app-card [title]="cat.name" [subtitle]="cat.productCount + ' products'">
                <div
                  class="flex aspect-[5/3] items-center justify-center rounded-xl bg-gradient-to-br from-primary/10 via-white to-accent/10"
                >
                  <span class="font-display text-2xl font-semibold text-primary/70">
                    {{ cat.name.charAt(0) }}
                  </span>
                </div>
              </app-card>
            </a>
          }
        </div>
      }
    </section>
  `,
})
export class CategoriesComponent implements OnInit {
  private readonly categoriesApi = inject(CategoryService);

  readonly categories = signal<Category[]>([]);
  readonly loading = signal(true);
  readonly error = signal<string | null>(null);

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.error.set(null);
    this.categoriesApi.getCategories().subscribe({
      next: (cats) => {
        this.categories.set(cats);
        this.loading.set(false);
      },
      error: (err) => {
        this.error.set(err?.error?.message ?? 'Something went wrong.');
        this.loading.set(false);
      },
    });
  }
}
