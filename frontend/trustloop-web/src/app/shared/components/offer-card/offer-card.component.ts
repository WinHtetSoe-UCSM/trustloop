import { Component, EventEmitter, Input, Output } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { Offer, OfferStatus } from '../../../core/models/offer.model';
import { formatMmk } from '../../../core/utils/format-mmk';
import { resolveMediaUrl } from '../../../core/utils/media-url';
import { OfferStatusBadgeComponent } from '../offer-status-badge/offer-status-badge.component';
import { ButtonComponent } from '../../ui/button/button.component';

@Component({
  selector: 'app-offer-card',
  standalone: true,
  imports: [DatePipe, RouterLink, LucideAngularModule, OfferStatusBadgeComponent, ButtonComponent],
  template: `
    <article class="rounded-2xl bg-white p-4 shadow-card">
      <div class="flex gap-3">
        <a [routerLink]="['/products', offer.productId]" class="h-16 w-16 shrink-0 overflow-hidden rounded-xl bg-slate-100">
          @if (imageUrl) {
            <img [src]="imageUrl" [alt]="offer.productTitle" class="h-full w-full object-cover" />
          } @else {
            <div class="flex h-full items-center justify-center text-slate-300">
              <lucide-icon name="image" [size]="20" />
            </div>
          }
        </a>
        <div class="min-w-0 flex-1">
          <div class="flex flex-wrap items-start justify-between gap-2">
            <div>
              <a
                [routerLink]="['/products', offer.productId]"
                class="font-semibold text-charcoal hover:text-primary"
              >
                {{ offer.productTitle }}
              </a>
              <p class="mt-0.5 text-sm text-slate-500">
                {{ perspective === 'received' ? 'From ' + offer.buyerName : 'To ' + offer.sellerName }}
              </p>
            </div>
            <app-offer-status-badge [status]="offer.status" />
          </div>
          <p class="mt-2 text-lg font-semibold text-primary">{{ formatPrice(offer.amount) }}</p>
          @if (offer.message) {
            <p class="mt-1 line-clamp-2 text-sm text-slate-600">{{ offer.message }}</p>
          }
          <p class="mt-2 text-xs text-slate-400">{{ offer.createdAt | date: 'medium' }}</p>
        </div>
      </div>

      @if (showActions) {
        <div class="mt-4 flex flex-wrap gap-2 border-t border-slate-100 pt-3">
          @if (perspective === 'received' && offer.status === OfferStatus.Pending) {
            <app-button size="sm" (click)="accept.emit(offer)">Accept</app-button>
            <app-button size="sm" variant="secondary" (click)="reject.emit(offer)">Reject</app-button>
            <app-button size="sm" variant="ghost" (click)="counter.emit(offer)">Counter</app-button>
          }
          @if (perspective === 'sent' && offer.status === OfferStatus.Pending) {
            <app-button size="sm" variant="ghost" (click)="cancelOffer.emit(offer)">Cancel</app-button>
          }
          <app-button size="sm" variant="secondary" (click)="chat.emit(offer)">
            <lucide-icon name="message-circle" [size]="14" />
            Chat
          </app-button>
        </div>
      }
    </article>
  `,
})
export class OfferCardComponent {
  readonly OfferStatus = OfferStatus;

  @Input({ required: true }) offer!: Offer;
  @Input() perspective: 'sent' | 'received' = 'sent';
  @Input() showActions = false;

  @Output() accept = new EventEmitter<Offer>();
  @Output() reject = new EventEmitter<Offer>();
  @Output() counter = new EventEmitter<Offer>();
  @Output() cancelOffer = new EventEmitter<Offer>();
  @Output() chat = new EventEmitter<Offer>();

  get imageUrl(): string {
    return resolveMediaUrl(this.offer.productImage);
  }

  formatPrice(amount: number): string {
    return formatMmk(amount);
  }
}
