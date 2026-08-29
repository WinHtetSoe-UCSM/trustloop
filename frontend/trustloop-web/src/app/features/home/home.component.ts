import { Component } from '@angular/core';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../shared/ui/button/button.component';
import { BadgeComponent } from '../../shared/ui/badge/badge.component';
import { EmptyStateComponent } from '../../shared/ui/empty-state/empty-state.component';

@Component({
  selector: 'app-home',
  standalone: true,
  imports: [RouterLink, ButtonComponent, BadgeComponent, EmptyStateComponent],
  template: `
    <section class="tl-container py-10 md:py-16">
      <div class="mx-auto max-w-3xl text-center">
        <app-badge variant="primary">Trusted marketplace</app-badge>
        <h1 class="mt-4 font-display text-4xl font-bold tracking-tight text-charcoal md:text-5xl">
          Buy &amp; sell with confidence on TrustLoop
        </h1>
        <p class="mt-4 text-lg text-slate-600">
          Discover great deals from verified sellers. List your items in minutes.
        </p>
        <div class="mt-8 flex flex-col items-center justify-center gap-3 sm:flex-row">
          <a routerLink="/products">
            <app-button size="lg">Browse Items</app-button>
          </a>
          <a routerLink="/sell">
            <app-button variant="secondary" size="lg">Start Selling</app-button>
          </a>
        </div>
      </div>

      <div class="mx-auto mt-16 max-w-xl">
        <app-empty-state
          title="Marketplace listings coming soon"
          description="Phase 1 is the foundation. Product browsing and listings will arrive in a later phase."
        />
      </div>
    </section>
  `,
})
export class HomeComponent {}
