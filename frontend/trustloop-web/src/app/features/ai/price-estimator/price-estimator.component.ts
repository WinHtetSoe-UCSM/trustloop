import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { CardComponent } from '../../../shared/ui/card/card.component';
import { InputComponent } from '../../../shared/ui/input/input.component';
import { SelectComponent, SelectOption } from '../../../shared/ui/select/select.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { CategoryService } from '../../../core/services/category.service';
import { AiService } from '../../../core/services/ai.service';
import { ToastService } from '../../../core/services/toast.service';
import {
  MYANMAR_LOCATIONS,
  PRODUCT_CONDITION_LABELS,
  ProductCondition,
} from '../../../core/models/product.model';
import { AiPriceEstimateResponse } from '../../../core/models/ai.model';
import { formatMmk } from '../../../core/utils/format-mmk';

@Component({
  selector: 'app-price-estimator',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    CardComponent,
    InputComponent,
    SelectComponent,
    ButtonComponent,
  ],
  template: `
    <section class="tl-container py-8">
      <h1 class="font-display text-3xl font-bold text-charcoal">AI Price Estimator</h1>
      <p class="mt-2 text-slate-500">
        Estimate a reasonable second-hand price range using TrustLoop marketplace data.
      </p>

      <div class="mt-8 grid gap-6 lg:grid-cols-2">
        <app-card title="Product details">
          <form [formGroup]="form" class="space-y-4" (ngSubmit)="estimate()">
            <app-select
              label="Category"
              formControlName="categoryId"
              placeholder="Select category"
              [options]="categoryOptions()"
            />
            <div class="grid gap-4 sm:grid-cols-2">
              <app-input label="Brand" formControlName="brand" placeholder="e.g. Apple" />
              <app-input label="Model" formControlName="model" placeholder="e.g. iPhone 13" />
            </div>
            <app-select
              label="Condition"
              formControlName="condition"
              placeholder="Select condition"
              [options]="conditionOptions"
            />
            <div class="grid gap-4 sm:grid-cols-2">
              <app-input label="Age" formControlName="age" placeholder="e.g. 2 years" />
              <app-input label="Storage" formControlName="storage" placeholder="e.g. 128GB" />
            </div>
            <app-input label="RAM / usage notes" formControlName="usage" placeholder="Optional" />
            <app-select
              label="Location"
              formControlName="location"
              placeholder="Select location"
              [options]="locationOptions"
            />
            <app-button type="submit" [disabled]="loading()">Get Estimate</app-button>
          </form>
        </app-card>

        <app-card title="Estimated Market Range">
          @if (loading()) {
            <p class="text-sm text-slate-500">Comparing marketplace listings…</p>
          } @else if (result()) {
            @if (result()!.insufficientData) {
              <p class="text-sm text-amber-700">{{ result()!.message || 'Insufficient marketplace data' }}</p>
            } @else {
              <p class="font-display text-2xl font-bold text-charcoal">
                {{ formatPrice(result()!.minPrice) }} – {{ formatPrice(result()!.maxPrice) }}
              </p>
              <p class="mt-3 text-sm text-slate-600">
                Suggested listing price
                <span class="font-semibold text-primary">{{ formatPrice(result()!.suggestedPrice) }}</span>
              </p>
              <p class="mt-2 text-sm text-slate-600">
                Confidence: <span class="font-medium text-charcoal">{{ result()!.confidence }}</span>
              </p>
              @if (result()!.reasoning.length) {
                <ul class="mt-4 list-disc space-y-1 pl-5 text-sm text-slate-600">
                  @for (reason of result()!.reasoning; track reason) {
                    <li>{{ reason }}</li>
                  }
                </ul>
              }
              @if (result()!.comparables.length) {
                <div class="mt-4">
                  <p class="text-sm font-medium text-charcoal">Comparables</p>
                  <ul class="mt-2 space-y-1 text-sm text-slate-600">
                    @for (c of result()!.comparables; track c.id) {
                      <li>
                        <a [routerLink]="['/products', c.id]" class="text-primary hover:underline">{{
                          c.title
                        }}</a>
                        — {{ formatPrice(c.price) }}
                      </li>
                    }
                  </ul>
                </div>
              }
            }
            <p class="mt-6 rounded-xl bg-slate-50 p-3 text-xs text-slate-500">
              AI estimates are informational only. Actual prices may vary based on condition, location,
              demand, and seller/buyer negotiation.
            </p>
          } @else {
            <p class="text-sm text-slate-500">Enter product details to see an estimated range.</p>
          }
        </app-card>
      </div>
    </section>
  `,
})
export class PriceEstimatorComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly categoriesApi = inject(CategoryService);
  private readonly ai = inject(AiService);
  private readonly toast = inject(ToastService);

  readonly categoryOptions = signal<SelectOption[]>([]);
  readonly loading = signal(false);
  readonly result = signal<AiPriceEstimateResponse | null>(null);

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

  readonly form = this.fb.nonNullable.group({
    categoryId: [''],
    brand: ['', Validators.required],
    model: [''],
    condition: [String(ProductCondition.Good)],
    age: [''],
    storage: [''],
    usage: [''],
    location: ['Yangon'],
  });

  ngOnInit(): void {
    this.categoriesApi.getCategories().subscribe({
      next: (cats) => this.categoryOptions.set(cats.map((c) => ({ label: c.name, value: c.id }))),
    });
  }

  estimate(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      this.toast.error('Brand is required for a better estimate.');
      return;
    }
    const raw = this.form.getRawValue();
    this.loading.set(true);
    this.ai
      .estimatePrice({
        categoryId: raw.categoryId || null,
        brand: raw.brand,
        model: raw.model || null,
        condition: Number(raw.condition) as ProductCondition,
        age: raw.age || null,
        storage: raw.storage || null,
        usage: raw.usage || null,
        location: raw.location || null,
      })
      .subscribe({
        next: (res) => {
          this.loading.set(false);
          this.result.set(res);
        },
        error: () => {
          this.loading.set(false);
          this.toast.error('Could not estimate price right now.');
        },
      });
  }

  formatPrice(value?: number | null): string {
    return value == null ? '—' : formatMmk(value);
  }
}
