import { Component } from '@angular/core';
import { CardComponent } from '../../../shared/ui/card/card.component';
import { EmptyStateComponent } from '../../../shared/ui/empty-state/empty-state.component';

@Component({
  selector: 'app-seller-dashboard',
  standalone: true,
  imports: [CardComponent, EmptyStateComponent],
  template: `
    <section class="tl-container py-8">
      <h1 class="font-display text-3xl font-bold text-charcoal">Seller Dashboard</h1>
      <p class="mt-2 text-slate-500">Manage your listings and sales.</p>

      <div class="mt-8 grid gap-4 sm:grid-cols-3">
        @for (stat of stats; track stat.label) {
          <app-card [title]="stat.label">
            <p class="text-3xl font-bold text-primary">{{ stat.value }}</p>
          </app-card>
        }
      </div>

      <app-empty-state
        class="mt-8 block"
        title="No active listings"
        description="Create your first listing to start selling on TrustLoop."

      />
    </section>
  `,
})
export class SellerDashboardComponent {
  readonly stats = [
    { label: 'Active Listings', value: '0' },
    { label: 'Pending Offers', value: '0' },
    { label: 'Total Sales', value: '0' },
  ];
}
