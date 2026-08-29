import { Component, OnInit, ViewChild, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { OfferCardComponent } from '../../../shared/components/offer-card/offer-card.component';
import { OfferModalComponent } from '../../../shared/components/offer-modal/offer-modal.component';
import { LoadingSpinnerComponent } from '../../../shared/ui/loading-spinner/loading-spinner.component';
import { EmptyStateComponent } from '../../../shared/ui/empty-state/empty-state.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { OfferService } from '../../../core/services/offer.service';
import { ConversationService } from '../../../core/services/conversation.service';
import { ToastService } from '../../../core/services/toast.service';
import { Offer } from '../../../core/models/offer.model';

@Component({
  selector: 'app-seller-offers',
  standalone: true,
  imports: [
    RouterLink,
    OfferCardComponent,
    OfferModalComponent,
    LoadingSpinnerComponent,
    EmptyStateComponent,
    ButtonComponent,
  ],
  template: `
    <section class="tl-container py-8">
      <div class="flex flex-wrap items-end justify-between gap-3">
        <div>
          <a routerLink="/seller/dashboard" class="text-sm text-primary hover:underline">
            ← Seller dashboard
          </a>
          <h1 class="mt-2 font-display text-3xl font-bold text-charcoal">Seller Offers</h1>
          <p class="mt-1 text-slate-500">Accept, reject, or counter buyer offers.</p>
        </div>
      </div>

      @if (loading()) {
        <app-loading-spinner class="mt-10 block" label="Loading offers…" />
      } @else if (offers().length === 0) {
        <app-empty-state
          class="mt-8 block"
          title="No offers yet"
          description="When buyers make offers on your listings, manage them here."
          [hasAction]="true"
        >
          <a action routerLink="/sell">
            <app-button>Create a listing</app-button>
          </a>
        </app-empty-state>
      } @else {
        <div class="mt-6 grid gap-4 lg:grid-cols-2">
          @for (offer of offers(); track offer.id) {
            <app-offer-card
              [offer]="offer"
              perspective="received"
              [showActions]="true"
              (accept)="onAccept($event)"
              (reject)="onReject($event)"
              (counter)="openCounter($event)"
              (chat)="onChat($event)"
            />
          }
        </div>
      }

      <app-offer-modal
        #counterModal
        [open]="counterOpen()"
        [listedPrice]="counterListed()"
        title="Counter offer"
        submitLabel="Send counter"
        [initialAmount]="counterListed()"
        (closed)="counterOpen.set(false)"
        (submitted)="onCounterSubmit($event)"
      />
    </section>
  `,
})
export class SellerOffersComponent implements OnInit {
  @ViewChild('counterModal') counterModal?: OfferModalComponent;

  private readonly offersApi = inject(OfferService);
  private readonly conversationsApi = inject(ConversationService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly offers = signal<Offer[]>([]);
  readonly loading = signal(true);
  readonly counterOpen = signal(false);
  readonly counterListed = signal(0);
  private counterTarget: Offer | null = null;

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading.set(true);
    this.offersApi.getReceived(1, 50).subscribe({
      next: (res) => {
        this.offers.set(res.items);
        this.loading.set(false);
      },
      error: () => {
        this.offers.set([]);
        this.loading.set(false);
        this.toast.error('Could not load offers.');
      },
    });
  }

  onAccept(offer: Offer): void {
    this.offersApi.accept(offer.id).subscribe({
      next: () => {
        this.toast.success('Offer accepted.');
        this.load();
      },
      error: (err) => this.toast.error(err?.error?.message ?? 'Could not accept offer.'),
    });
  }

  onReject(offer: Offer): void {
    this.offersApi.reject(offer.id).subscribe({
      next: () => {
        this.toast.success('Offer rejected.');
        this.load();
      },
      error: (err) => this.toast.error(err?.error?.message ?? 'Could not reject offer.'),
    });
  }

  openCounter(offer: Offer): void {
    this.counterTarget = offer;
    this.counterListed.set(offer.amount);
    this.counterOpen.set(true);
  }

  onCounterSubmit(payload: { amount: number; message: string }): void {
    const target = this.counterTarget;
    if (!target) {
      return;
    }
    this.offersApi
      .counter(target.id, { amount: payload.amount, message: payload.message || null })
      .subscribe({
        next: () => {
          this.counterOpen.set(false);
          this.toast.success('Counter offer sent.');
          this.load();
        },
        error: (err) => {
          this.counterModal?.resetSubmitting();
          this.toast.error(err?.error?.message ?? 'Could not send counter offer.');
        },
      });
  }

  onChat(offer: Offer): void {
    this.conversationsApi.list(1, 50).subscribe({
      next: (res) => {
        const existing = res.items.find(
          (c) => c.productId === offer.productId && c.buyerId === offer.buyerId
        );
        if (existing) {
          this.router.navigate(['/messages'], { queryParams: { id: existing.id } });
          return;
        }
        // Buyer role can always getOrCreate; seller falls back if they are the buyer somehow
        this.conversationsApi.getOrCreate({ productId: offer.productId }).subscribe({
          next: (c) => this.router.navigate(['/messages'], { queryParams: { id: c.id } }),
          error: () =>
            this.toast.error('No chat yet. Wait for the buyer to message, or open Messages.'),
        });
      },
      error: () => this.toast.error('Could not open chat.'),
    });
  }
}
