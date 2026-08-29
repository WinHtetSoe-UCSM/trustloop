import { Component, Input } from '@angular/core';
import { BadgeComponent, BadgeVariant } from '../../ui/badge/badge.component';
import { OfferStatus, OFFER_STATUS_LABELS } from '../../../core/models/offer.model';

@Component({
  selector: 'app-offer-status-badge',
  standalone: true,
  imports: [BadgeComponent],
  template: `<app-badge [variant]="variant">{{ label }}</app-badge>`,
})
export class OfferStatusBadgeComponent {
  @Input({ required: true }) status!: OfferStatus;

  get label(): string {
    return OFFER_STATUS_LABELS[this.status] ?? 'Unknown';
  }

  get variant(): BadgeVariant {
    switch (this.status) {
      case OfferStatus.Accepted:
        return 'success';
      case OfferStatus.Pending:
      case OfferStatus.Countered:
        return 'warning';
      case OfferStatus.Rejected:
      case OfferStatus.Cancelled:
      case OfferStatus.Expired:
        return 'default';
      default:
        return 'primary';
    }
  }
}
