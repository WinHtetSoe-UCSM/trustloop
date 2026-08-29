import { Component, OnInit, ViewChild, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { OfferCardComponent } from '../../shared/components/offer-card/offer-card.component';
import { OfferModalComponent } from '../../shared/components/offer-modal/offer-modal.component';
import { LoadingSpinnerComponent } from '../../shared/ui/loading-spinner/loading-spinner.component';
import { EmptyStateComponent } from '../../shared/ui/empty-state/empty-state.component';
import { ButtonComponent } from '../../shared/ui/button/button.component';
import { OfferService } from '../../core/services/offer.service';
import { ConversationService } from '../../core/services/conversation.service';
import { ToastService } from '../../core/services/toast.service';
import { Offer, OfferStatus } from '../../core/models/offer.model';

type OffersTab = 'sent' | 'received';

@Component({
  selector: 'app-profile-offers',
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
          <a routerLink="/profile" class="text-sm text-primary hover:underline">← Profile</a>
          <h1 class="mt-2 font-display text-3xl font-bold text-charcoal">My Offers</h1>
        </div>
        <a routerLink="/seller/offers" class="text-sm font-medium text-primary hover:underline">
          Seller inbox →
        </a>
      </div>

      <div class="mt-6 flex gap-2 border-b border-slate-200">
        <button
          type="button"
          class="border-b-2 px-4 py-2 text-sm font-medium transition"
          [class.border-primary]="tab() === 'sent'"
          [class.text-primary]="tab() === 'sent'"
          [class.border-transparent]="tab() !== 'sent'"
          [class.text-slate-500]="tab() !== 'sent'"
          (click)="setTab('sent')"
        >
          Sent
        </button>
        <button
          type="button"
          class="border-b-2 px-4 py-2 text-sm font-medium transition"
          [class.border-primary]="tab() === 'received'"
          [class.text-primary]="tab() === 'received'"
          [class.border-transparent]="tab() !== 'received'"
          [class.text-slate-500]="tab() !== 'received'"
          (click)="setTab('received')"
        >
          Received
        </button>
      </div>

      @if (loading()) {
        <app-loading-spinner class="mt-10 block" label="Loading offers…" />
      } @else if (offers().length === 0) {
        <app-empty-state
          class="mt-8 block"
          [title]="tab() === 'sent' ? 'No sent offers' : 'No received offers'"
          [description]="
            tab() === 'sent'
              ? 'Offers you make on listings will appear here.'
              : 'When buyers offer on your listings, they show up here.'
          "
          [hasAction]="tab() === 'sent'"
        >
          @if (tab() === 'sent') {
            <a action routerLink="/products">
              <app-button>Browse products</app-button>
            </a>
          }
        </app-empty-state>
      } @else {
        <div class="mt-6 grid gap-4 lg:grid-cols-2">
          @for (offer of offers(); track offer.id) {
            <app-offer-card
              [offer]="offer"
              [perspective]="tab()"
              [showActions]="true"
              (accept)="onAccept($event)"
              (reject)="onReject($event)"
              (counter)="openCounter($event)"
              (cancelOffer)="onCancel($event)"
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
export class ProfileOffersComponent implements OnInit {
  @ViewChild('counterModal') counterModal?: OfferModalComponent;

  private readonly offersApi = inject(OfferService);
  private readonly conversationsApi = inject(ConversationService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly tab = signal<OffersTab>('sent');
  readonly offers = signal<Offer[]>([]);
  readonly loading = signal(true);
  readonly counterOpen = signal(false);
  readonly counterListed = signal(0);
  private counterTarget: Offer | null = null;

  ngOnInit(): void {
    this.load();
  }

  setTab(tab: OffersTab): void {
    this.tab.set(tab);
    this.load();
  }

  load(): void {
    this.loading.set(true);
    const req$ =
      this.tab() === 'sent'
        ? this.offersApi.getMine(1, 50)
        : this.offersApi.getReceived(1, 50);

    req$.subscribe({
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
      next: (updated) => {
        this.replaceOffer(updated);
        this.toast.success('Offer accepted.');
      },
      error: (err) => this.toast.error(err?.error?.message ?? 'Could not accept offer.'),
    });
  }

  onReject(offer: Offer): void {
    this.offersApi.reject(offer.id).subscribe({
      next: (updated) => {
        this.replaceOffer(updated);
        this.toast.success('Offer rejected.');
      },
      error: (err) => this.toast.error(err?.error?.message ?? 'Could not reject offer.'),
    });
  }

  onCancel(offer: Offer): void {
    this.offersApi.cancel(offer.id).subscribe({
      next: (updated) => {
        this.replaceOffer(updated);
        this.toast.success('Offer cancelled.');
      },
      error: (err) => this.toast.error(err?.error?.message ?? 'Could not cancel offer.'),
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
    if (this.tab() === 'received') {
      this.conversationsApi.list(1, 50).subscribe({
        next: (res) => {
          const existing = res.items.find(
            (c) => c.productId === offer.productId && c.buyerId === offer.buyerId
          );
          if (existing) {
            this.router.navigate(['/messages'], { queryParams: { id: existing.id } });
            return;
          }
          this.toast.error('No chat yet for this offer. Ask the buyer to message you.');
        },
        error: () => this.toast.error('Could not open chat.'),
      });
      return;
    }

    this.conversationsApi.getOrCreate({ productId: offer.productId }).subscribe({
      next: (c) => this.router.navigate(['/messages'], { queryParams: { id: c.id } }),
      error: (err) => this.toast.error(err?.error?.message ?? 'Could not open chat.'),
    });
  }

  private replaceOffer(updated: Offer): void {
    this.offers.update((list) =>
      list.map((o) => (o.id === updated.id || o.parentOfferId === updated.id ? updated : o))
        .map((o) => (o.id === updated.id ? updated : o))
    );
    // Prefer reload for counter chains
    if (updated.status === OfferStatus.Countered || updated.status === OfferStatus.Accepted) {
      this.load();
    }
  }
}
