import { Component, OnInit, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { CardComponent } from '../../../shared/ui/card/card.component';
import { InputComponent } from '../../../shared/ui/input/input.component';
import { SelectComponent, SelectOption } from '../../../shared/ui/select/select.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { EmptyStateComponent } from '../../../shared/ui/empty-state/empty-state.component';
import { LoadingSpinnerComponent } from '../../../shared/ui/loading-spinner/loading-spinner.component';
import { BadgeComponent } from '../../../shared/ui/badge/badge.component';
import { CategoryService } from '../../../core/services/category.service';
import { ProductService } from '../../../core/services/product.service';
import { ImageUploadService } from '../../../core/services/image-upload.service';
import { ToastService } from '../../../core/services/toast.service';
import {
  MYANMAR_LOCATIONS,
  PRODUCT_CONDITION_LABELS,
  PRODUCT_STATUS_LABELS,
  ProductCondition,
  ProductDetail,
  ProductImage,
  ProductStatus,
} from '../../../core/models/product.model';
import { resolveMediaUrl } from '../../../core/utils/media-url';

@Component({
  selector: 'app-edit-product',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    LucideAngularModule,
    CardComponent,
    InputComponent,
    SelectComponent,
    ButtonComponent,
    EmptyStateComponent,
    LoadingSpinnerComponent,
    BadgeComponent,
  ],
  template: `
    <section class="tl-container py-8">
      <a routerLink="/profile" class="mb-4 inline-flex items-center gap-1 text-sm text-primary hover:underline">
        <lucide-icon name="chevron-left" [size]="16" />
        Back to profile
      </a>

      <h1 class="font-display text-3xl font-bold text-charcoal">Edit listing</h1>
      <p class="mt-2 text-slate-500">Update details, photos, and listing status.</p>

      @if (loading()) {
        <div class="mt-8">
          <app-loading-spinner label="Loading listing..." />
        </div>
      } @else if (error()) {
        <app-empty-state class="mt-8 block" title="Unable to edit" [description]="error()!" [hasAction]="true">
          <a action routerLink="/products">
            <app-button>Browse products</app-button>
          </a>
        </app-empty-state>
      } @else {
        <div class="mt-8 grid gap-6 lg:grid-cols-[1fr_320px]">
          <app-card title="Listing details">
            <form [formGroup]="form" (ngSubmit)="onSave()" class="space-y-4">
              <app-select
                label="Category"
                formControlName="categoryId"
                placeholder="Select category"
                [options]="categoryOptions()"
              />
              <app-input label="Title" formControlName="title" />
              <div class="grid gap-4 sm:grid-cols-2">
                <app-input label="Brand" formControlName="brand" />
                <app-input label="Model" formControlName="model" />
              </div>
              <div class="grid gap-4 sm:grid-cols-2">
                <app-input label="Price (MMK)" type="number" formControlName="price" />
                <app-select
                  label="Condition"
                  formControlName="condition"
                  [options]="conditionOptions"
                />
              </div>
              <app-select label="Location" formControlName="location" [options]="locationOptions" />
              <app-select label="Status" formControlName="status" [options]="statusOptions" />

              <div class="space-y-1.5">
                <label class="block text-sm font-medium text-charcoal" for="edit-description"
                  >Description</label
                >
                <textarea
                  id="edit-description"
                  formControlName="description"
                  rows="5"
                  class="block w-full rounded-xl border border-slate-200 bg-white px-4 py-2.5 text-sm text-charcoal shadow-card focus:border-primary focus:outline-none focus:ring-2 focus:ring-primary/20"
                ></textarea>
              </div>

              <app-button type="submit" [disabled]="saving()">Save changes</app-button>
            </form>
          </app-card>

          <div class="space-y-6">
            <app-card title="Photos">
              <div class="space-y-3">
                @for (img of images(); track img.id) {
                  <div class="flex items-center gap-3 rounded-xl border border-slate-100 p-2">
                    <img
                      [src]="media(img.imageUrl)"
                      alt=""
                      class="h-14 w-14 rounded-lg object-cover"
                    />
                    <div class="min-w-0 flex-1">
                      @if (img.isPrimary) {
                        <app-badge variant="primary">Primary</app-badge>
                      } @else {
                        <button
                          type="button"
                          class="text-xs font-medium text-primary hover:underline"
                          (click)="setPrimary(img)"
                        >
                          Set as primary
                        </button>
                      }
                    </div>
                    <button
                      type="button"
                      class="rounded-lg p-2 text-slate-400 hover:bg-red-50 hover:text-red-600"
                      aria-label="Delete image"
                      (click)="deleteImage(img)"
                    >
                      <lucide-icon name="trash-2" [size]="16" />
                    </button>
                  </div>
                }

                <label
                  class="flex cursor-pointer items-center justify-center gap-2 rounded-xl border border-dashed border-slate-300 px-3 py-4 text-sm text-slate-600 hover:border-primary hover:text-primary"
                >
                  <lucide-icon name="upload" [size]="16" />
                  Add photo
                  <input type="file" accept="image/*" class="sr-only" (change)="onUpload($event)" />
                </label>
              </div>
            </app-card>

            <app-card title="Danger zone">
              <p class="mb-4 text-sm text-slate-500">
                Permanently remove this listing from TrustLoop.
              </p>
              <app-button type="button" variant="danger" [disabled]="deleting()" (click)="onDelete()">
                <lucide-icon name="trash-2" [size]="16" />
                Delete listing
              </app-button>
            </app-card>
          </div>
        </div>
      }
    </section>
  `,
})
export class EditProductComponent implements OnInit {
  private readonly fb = inject(FormBuilder);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly categoriesApi = inject(CategoryService);
  private readonly productsApi = inject(ProductService);
  private readonly imagesApi = inject(ImageUploadService);
  private readonly toast = inject(ToastService);

  readonly loading = signal(true);
  readonly saving = signal(false);
  readonly deleting = signal(false);
  readonly error = signal<string | null>(null);
  readonly productId = signal('');
  readonly images = signal<ProductImage[]>([]);
  readonly categoryOptions = signal<SelectOption[]>([]);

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

  readonly statusOptions: SelectOption[] = [
    { label: PRODUCT_STATUS_LABELS[ProductStatus.Active], value: String(ProductStatus.Active) },
    { label: PRODUCT_STATUS_LABELS[ProductStatus.Reserved], value: String(ProductStatus.Reserved) },
    { label: PRODUCT_STATUS_LABELS[ProductStatus.Sold], value: String(ProductStatus.Sold) },
    { label: PRODUCT_STATUS_LABELS[ProductStatus.Hidden], value: String(ProductStatus.Hidden) },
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
    price: ['', Validators.required],
    condition: ['', Validators.required],
    description: ['', [Validators.required, Validators.minLength(10)]],
    location: ['', Validators.required],
    status: [String(ProductStatus.Active), Validators.required],
  });

  ngOnInit(): void {
    this.categoriesApi.getCategories().subscribe({
      next: (cats) => {
        this.categoryOptions.set(cats.map((c) => ({ label: c.name, value: c.id })));
      },
    });

    const id = this.route.snapshot.paramMap.get('id');
    if (!id) {
      this.error.set('Missing product id.');
      this.loading.set(false);
      return;
    }

    this.productId.set(id);
    this.productsApi.getProduct(id).subscribe({
      next: (product) => {
        if (!product.isOwner) {
          this.error.set('You are not allowed to edit this listing.');
          this.loading.set(false);
          return;
        }
        this.patchForm(product);
        this.images.set(product.images);
        this.loading.set(false);
      },
      error: (err) => {
        const status = err?.status;
        if (status === 403) {
          this.error.set('You are not allowed to edit this listing.');
        } else if (status === 404) {
          this.error.set('Listing not found.');
        } else {
          this.error.set(err?.error?.message ?? 'Could not load listing.');
        }
        this.loading.set(false);
      },
    });
  }

  media(url: string): string {
    return resolveMediaUrl(url);
  }

  onSave(): void {
    this.form.markAllAsTouched();
    if (this.form.invalid) {
      this.toast.error('Please fix the form errors.');
      return;
    }

    const raw = this.form.getRawValue();
    const price = Number(raw.price);
    if (!(price > 0)) {
      this.toast.error('Price must be greater than zero.');
      return;
    }

    this.saving.set(true);
    this.productsApi
      .updateProduct(this.productId(), {
        categoryId: raw.categoryId,
        title: raw.title.trim(),
        description: raw.description.trim(),
        price,
        condition: Number(raw.condition) as ProductCondition,
        brand: raw.brand.trim() || null,
        model: raw.model.trim() || null,
        location: raw.location,
        status: Number(raw.status) as ProductStatus,
      })
      .subscribe({
        next: (product) => {
          this.toast.success('Listing updated.');
          this.patchForm(product);
          this.images.set(product.images);
          this.saving.set(false);
        },
        error: (err) => {
          this.toast.error(err?.error?.message ?? 'Could not save changes.');
          this.saving.set(false);
        },
      });
  }

  onUpload(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0];
    if (!file) {
      return;
    }

    this.imagesApi.uploadProductImage(this.productId(), file).subscribe({
      next: (img) => {
        this.images.update((list) => [...list, img]);
        this.toast.success('Photo uploaded.');
        input.value = '';
      },
      error: (err) => {
        this.toast.error(err?.error?.message ?? 'Upload failed.');
        input.value = '';
      },
    });
  }

  setPrimary(img: ProductImage): void {
    this.imagesApi.setPrimaryImage(this.productId(), img.id).subscribe({
      next: () => {
        this.images.update((list) =>
          list.map((item) => ({ ...item, isPrimary: item.id === img.id }))
        );
        this.toast.success('Primary photo updated.');
      },
      error: () => this.toast.error('Could not set primary photo.'),
    });
  }

  deleteImage(img: ProductImage): void {
    if (!confirm('Delete this photo?')) {
      return;
    }
    this.imagesApi.deleteProductImage(this.productId(), img.id).subscribe({
      next: () => {
        this.images.update((list) => list.filter((item) => item.id !== img.id));
        this.toast.success('Photo deleted.');
      },
      error: () => this.toast.error('Could not delete photo.'),
    });
  }

  onDelete(): void {
    if (!confirm('Delete this listing permanently?')) {
      return;
    }
    this.deleting.set(true);
    this.productsApi.deleteProduct(this.productId()).subscribe({
      next: () => {
        this.toast.success('Listing deleted.');
        this.router.navigate(['/profile']);
      },
      error: (err) => {
        this.toast.error(err?.error?.message ?? 'Could not delete listing.');
        this.deleting.set(false);
      },
    });
  }

  private patchForm(product: ProductDetail): void {
    this.form.patchValue({
      categoryId: product.category.id,
      title: product.title,
      brand: product.brand ?? '',
      model: product.model ?? '',
      price: String(product.price),
      condition: String(product.condition),
      description: product.description,
      location: product.location ?? '',
      status: String(product.status),
    });
  }
}
