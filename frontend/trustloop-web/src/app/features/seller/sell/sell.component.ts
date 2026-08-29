import { Component } from '@angular/core';
import { CardComponent } from '../../../shared/ui/card/card.component';
import { InputComponent } from '../../../shared/ui/input/input.component';
import { SelectComponent } from '../../../shared/ui/select/select.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';

@Component({
  selector: 'app-sell',
  standalone: true,
  imports: [ReactiveFormsModule, CardComponent, InputComponent, SelectComponent, ButtonComponent],
  template: `
    <section class="tl-container py-8">
      <h1 class="font-display text-3xl font-bold text-charcoal">Sell an Item</h1>
      <p class="mt-2 text-slate-500">List your item on TrustLoop — form placeholder for Phase 2.</p>

      <app-card class="mt-8 block" title="Listing Details">
        <form [formGroup]="form" class="space-y-4">
          <app-input label="Title" formControlName="title" placeholder="What are you selling?" />
          <app-input label="Price" type="number" formControlName="price" placeholder="0.00" />
          <app-select
            label="Category"
            formControlName="category"
            placeholder="Select category"
            [options]="categories"
          />
          <app-input label="Description" formControlName="description" placeholder="Describe your item..." />
          <app-button type="button">Publish Listing</app-button>
        </form>
      </app-card>
    </section>
  `,
})
export class SellComponent {
  private readonly fb = new FormBuilder();

  readonly categories = [
    { label: 'Electronics', value: 'electronics' },
    { label: 'Fashion', value: 'fashion' },
    { label: 'Home', value: 'home' },
    { label: 'Sports', value: 'sports' },
  ];

  readonly form = this.fb.nonNullable.group({
    title: [''],
    price: [''],
    category: [''],
    description: [''],
  });
}
