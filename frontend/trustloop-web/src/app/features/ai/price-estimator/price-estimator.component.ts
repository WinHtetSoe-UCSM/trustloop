import { Component } from '@angular/core';
import { FormBuilder, ReactiveFormsModule } from '@angular/forms';
import { CardComponent } from '../../../shared/ui/card/card.component';
import { InputComponent } from '../../../shared/ui/input/input.component';
import { SelectComponent } from '../../../shared/ui/select/select.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';

@Component({
  selector: 'app-price-estimator',
  standalone: true,
  imports: [ReactiveFormsModule, CardComponent, InputComponent, SelectComponent, ButtonComponent],
  template: `
    <section class="tl-container py-8">
      <h1 class="font-display text-3xl font-bold text-charcoal">AI Price Estimator</h1>
      <p class="mt-2 text-slate-500">Get a suggested price range for your item.</p>

      <app-card class="mt-8 block" title="Estimate Price" subtitle="Phase 2 placeholder">
        <form [formGroup]="form" class="space-y-4">
          <app-input label="Item name" formControlName="name" placeholder="Item name" />
          <app-select
            label="Category"
            formControlName="category"
            placeholder="Select category"
            [options]="categories"
          />
          <app-input label="Condition" formControlName="condition" placeholder="e.g. Good, minor wear" />
          <app-button type="button">Get Estimate</app-button>
        </form>
        <div class="mt-6 rounded-xl border border-dashed border-slate-200 p-4 text-sm text-slate-500">
          Estimated price range will appear here in Phase 2.
        </div>
      </app-card>
    </section>
  `,
})
export class PriceEstimatorComponent {
  private readonly fb = new FormBuilder();

  readonly categories = [
    { label: 'Electronics', value: 'electronics' },
    { label: 'Fashion', value: 'fashion' },
    { label: 'Home', value: 'home' },
    { label: 'Sports', value: 'sports' },
  ];

  readonly form = this.fb.nonNullable.group({
    name: [''],
    category: [''],
    condition: [''],
  });
}
