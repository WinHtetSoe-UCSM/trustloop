import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { forkJoin, of } from 'rxjs';
import { switchMap } from 'rxjs/operators';
import { CardComponent } from '../../../shared/ui/card/card.component';
import { InputComponent } from '../../../shared/ui/input/input.component';
import { SelectComponent, SelectOption } from '../../../shared/ui/select/select.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { LoadingSpinnerComponent } from '../../../shared/ui/loading-spinner/loading-spinner.component';
import { AiListingAssistantComponent } from '../../../shared/components/ai-listing-assistant/ai-listing-assistant.component';
import { ListingQualityComponent } from '../../../shared/components/listing-quality/listing-quality.component';
import { CategoryService } from '../../../core/services/category.service';
import { ProductService } from '../../../core/services/product.service';
import { ImageUploadService } from '../../../core/services/image-upload.service';
import { ToastService } from '../../../core/services/toast.service';
import {
  MYANMAR_LOCATIONS,
  PRODUCT_CONDITION_LABELS,
  ProductCondition,
} from '../../../core/models/product.model';

@Component({
  selector: 'app-sell',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    LucideAngularModule,
    CardComponent,
    InputComponent,
    SelectComponent,
    ButtonComponent,
    LoadingSpinnerComponent,
    AiListingAssistantComponent,
    ListingQualityComponent,
  ],
  template: `
    <section class="tl-container py-8">
      <h1 class="font-display text-3xl font-bold text-charcoal">Sell an Item</h1>
      <p class="mt-2 text-slate-500">List your item on TrustLoop in a few steps.</p>

      <div class="mt-8 grid gap-6 lg:grid-cols-[1.4fr_1fr]">
        <app-card class="block" title="Listing details">
          @if (submitting()) {
            <app-loading-spinner label="Publishing your listing..." />
          } @else {
            <form [formGroup]="form" (ngSubmit)="onSubmit()" class="space-y-4">
              <app-select
                label="Category"
                formControlName="categoryId"
                placeholder="Select category"
                [options]="categoryOptions()"
                [error]="fieldError('categoryId')"
              />
              <app-input
                label="Title"
                formControlName="title"
                placeholder="What are you selling?"
                [error]="fieldError('title')"
              />
              <div class="grid gap-4 sm:grid-cols-2">
                <app-input label="Brand" formControlName="brand" placeholder="Optional" />
                <app-input label="Model" formControlName="model" placeholder="Optional" />
              </div>
              <div class="grid gap-4 sm:grid-cols-2">
                <app-input
                  label="Price (MMK)"
                  type="number"
                  formControlName="price"
                  placeholder="0"
                  [error]="fieldError('price')"
                />
                <app-select
                  label="Condition"
                  formControlName="condition"
                  placeholder="Select condition"
                  [options]="conditionOptions"
                  [error]="fieldError('condition')"
                />
              </div>
              <app-select
                label="Location"
                formControlName="location"
                placeholder="Select location"
                [options]="locationOptions"
                [error]="fieldError('location')"
              />

              <div class="space-y-1.5">
                <label class="block text-sm font-medium text-charcoal" for="sell-description"
                  >Description</label
                >
                <textarea
                  id="sell-description"
                  formControlName="description"
                  rows="5"
                  placeholder="Describe your item... e.g. iPhone 13, 128GB, Battery 87%, Used 2 years, No repair, Small scratches"
                  class="block w-full rounded-xl border border-slate-200 bg-white px-4 py-2.5 text-sm text-charcoal shadow-card placeholder:text-slate-400 focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
                ></textarea>
                @if (fieldError('description')) {
                  <p class="text-xs text-red-600">{{ fieldError('description') }}</p>
                }
              </div>

              <div class="space-y-1.5">
                <label class="block text-sm font-medium text-charcoal" for="sell-images"
                  >Photos</label
                >
                <label
                  for="sell-images"
                  class="flex cursor-pointer flex-col items-center justify-center gap-2 rounded-2xl border border-dashed border-slate-300 bg-slate-50 px-4 py-8 text-center transition hover:border-primary hover:bg-primary/5"
                >
                  <lucide-icon name="upload" [size]="28" class="text-primary" />
                  <span class="text-sm font-medium text-charcoal">Upload product photos</span>
                  <span class="text-xs text-slate-500">At least one image required</span>
                  <input
                    id="sell-images"
                    type="file"
                    accept="image/*"
                    multiple
                    class="sr-only"
                    (change)="onFilesSelected($event)"
                  />
                </label>
                @if (imageError()) {
                  <p class="text-xs text-red-600">{{ imageError() }}</p>
                }
                @if (selectedFiles().length > 0) {
                  <ul class="mt-2 space-y-1 text-sm text-slate-600">
                    @for (file of selectedFiles(); track file.name + $index) {
                      <li class="flex items-center gap-2">
                        <lucide-icon name="image" [size]="14" />
                        {{ file.name }}
                      </li>
                    }
                  </ul>
                }
              </div>

              <app-button type="submit" [disabled]="submitting()">Publish listing</app-button>
            </form>
          }
        </app-card>

        <div class="space-y-4">
          <app-ai-listing-assistant
            [title]="form.controls.title.value"
            [description]="form.controls.description.value"
            [brand]="form.controls.brand.value"
            [model]="form.controls.model.value"
            [location]="form.controls.location.value"
            [categoryId]="form.controls.categoryId.value"
            [price]="priceValue"
            [condition]="conditionValue"
            (applySuggestion)="applyAiSuggestion($event)"
          />
          <app-listing-quality
            [title]="form.controls.title.value"
            [description]="form.controls.description.value"
            [brand]="form.controls.brand.value"
            [model]="form.controls.model.value"
            [location]="form.controls.location.value"
            [categoryId]="form.controls.categoryId.value"
            [price]="priceValue"
            [condition]="conditionValue"
            [imageCount]="selectedFiles().length"
            (improve)="scrollToAssistant()"
          />
          <a routerLink="/ai/price-estimator" class="block text-sm font-medium text-primary hover:underline">
            Need a price range? Open AI Price Estimator
          </a>
        </div>
      </div>
    </section>
  `,
})
export class SellComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly categoriesApi = inject(CategoryService);
  private readonly productsApi = inject(ProductService);
  private readonly imagesApi = inject(ImageUploadService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly categoryOptions = signal<SelectOption[]>([]);
  readonly selectedFiles = signal<File[]>([]);
  readonly imageError = signal('');
  readonly submitting = signal(false);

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
    categoryId: ['', Validators.required],
    title: ['', [Validators.required, Validators.minLength(3)]],
    brand: [''],
    model: [''],
    price: ['', [Validators.required]],
    condition: ['', Validators.required],
    description: ['', [Validators.required, Validators.minLength(10)]],
    location: ['', Validators.required],
  });

  ngOnInit(): void {
    this.categoriesApi.getCategories().subscribe({
      next: (cats) => {
        this.categoryOptions.set(cats.map((c) => ({ label: c.name, value: c.id })));
      },
      error: () => this.toast.error('Could not load categories.'),
    });
  }

  onFilesSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    const files = input.files ? Array.from(input.files) : [];
    this.selectedFiles.set(files);
    this.imageError.set(files.length === 0 ? 'At least one image is required.' : '');
  }

  fieldError(name: string): string {
    const control = this.form.get(name);
    if (!control || !control.touched || !control.invalid) {
      return '';
    }
    if (control.hasError('required')) {
      return 'This field is required.';
    }
    if (control.hasError('minlength')) {
      return 'Please enter more detail.';
    }
    return 'Invalid value.';
  }

  get priceValue(): number | null {
    const n = Number(this.form.controls.price.value);
    return Number.isFinite(n) && n > 0 ? n : null;
  }

  get conditionValue(): ProductCondition | null {
    const raw = this.form.controls.condition.value;
    if (raw === '' || raw == null) return null;
    return Number(raw) as ProductCondition;
  }

  applyAiSuggestion(suggestion: { title: string; description: string }): void {
    if (suggestion.title) {
      this.form.controls.title.setValue(suggestion.title);
    }
    if (suggestion.description) {
      this.form.controls.description.setValue(suggestion.description);
    }
    this.toast.success('AI suggestion applied. Review before publishing.');
  }

  scrollToAssistant(): void {
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  onSubmit(): void {
    this.form.markAllAsTouched();
    if (this.selectedFiles().length === 0) {
      this.imageError.set('At least one image is required.');
    }
    if (this.form.invalid || this.selectedFiles().length === 0) {
      return;
    }

    const raw = this.form.getRawValue();
    const price = Number(raw.price);
    if (!(price > 0)) {
      this.toast.error('Price must be greater than zero.');
      return;
    }

    this.submitting.set(true);

    this.productsApi
      .createProduct({
        categoryId: raw.categoryId,
        title: raw.title.trim(),
        description: raw.description.trim(),
        price,
        condition: Number(raw.condition) as ProductCondition,
        brand: raw.brand.trim() || null,
        model: raw.model.trim() || null,
        location: raw.location,
      })
      .pipe(
        switchMap((product) => {
          const uploads = this.selectedFiles().map((file) =>
            this.imagesApi.uploadProductImage(product.id, file)
          );
          return uploads.length
            ? forkJoin(uploads).pipe(switchMap(() => of(product)))
            : of(product);
        })
      )
      .subscribe({
        next: (product) => {
          this.toast.success('Listing published!');
          this.router.navigate(['/products', product.id]);
        },
        error: (err) => {
          const message = err?.error?.message ?? 'Could not publish listing.';
          this.toast.error(message);
          this.submitting.set(false);
        },
      });
  }
}
