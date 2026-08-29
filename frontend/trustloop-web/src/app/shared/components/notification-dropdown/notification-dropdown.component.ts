import { Component, HostListener, OnInit, inject, signal } from '@angular/core';
import { DatePipe, NgClass } from '@angular/common';
import { Router } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { AuthService } from '../../../core/services/auth.service';
import { NotificationService } from '../../../core/services/notification.service';
import { AppNotification, NotificationType } from '../../../core/models/notification.model';

@Component({
  selector: 'app-notification-dropdown',
  standalone: true,
  imports: [DatePipe, NgClass, LucideAngularModule],
  template: `
    @if (auth.isAuthenticated()) {
      <div class="relative">
        <button
          type="button"
          class="relative rounded-lg p-2 text-slate-600 hover:bg-slate-100"
          aria-label="Notifications"
          (click)="toggle($event)"
        >
          <lucide-icon name="bell" [size]="20" />
          @if (notifications.unreadCount() > 0) {
            <span
              class="absolute right-1 top-1 inline-flex h-4 min-w-4 items-center justify-center rounded-full bg-accent px-1 text-xs font-bold text-white"
            >
              {{ notifications.unreadCount() > 9 ? '9+' : notifications.unreadCount() }}
            </span>
          }
        </button>

        @if (open()) {
          <div
            class="absolute right-0 z-50 mt-2 w-80 overflow-hidden rounded-2xl border border-slate-200 bg-white shadow-elevated"
            (click)="$event.stopPropagation()"
          >
            <div class="flex items-center justify-between border-b border-slate-100 px-4 py-3">
              <p class="font-semibold text-charcoal">Notifications</p>
              @if (hasUnread()) {
                <button
                  type="button"
                  class="text-xs font-medium text-primary hover:underline"
                  (click)="markAll()"
                >
                  Mark all read
                </button>
              }
            </div>

            <div class="max-h-80 overflow-y-auto">
              @if (loading()) {
                <p class="px-4 py-6 text-center text-sm text-slate-500">Loading…</p>
              } @else if (items().length === 0) {
                <p class="px-4 py-6 text-center text-sm text-slate-500">You're all caught up.</p>
              } @else {
                @for (n of items(); track n.id) {
                  <button
                    type="button"
                    class="flex w-full flex-col gap-0.5 border-b border-slate-50 px-4 py-3 text-left hover:bg-slate-50"
                    [ngClass]="!n.isRead ? 'bg-primary/5' : ''"
                    (click)="openNotification(n)"
                  >
                    <p class="text-sm font-medium text-charcoal">{{ n.title }}</p>
                    <p class="line-clamp-2 text-xs text-slate-500">{{ n.message }}</p>
                    <p class="text-xs text-slate-400">{{ n.createdAt | date: 'short' }}</p>
                  </button>
                }
              }
            </div>
          </div>
        }
      </div>
    }
  `,
})
export class NotificationDropdownComponent implements OnInit {
  readonly auth = inject(AuthService);
  readonly notifications = inject(NotificationService);
  private readonly router = inject(Router);

  readonly open = signal(false);
  readonly loading = signal(false);
  readonly items = signal<AppNotification[]>([]);

  ngOnInit(): void {
    if (this.auth.isAuthenticated()) {
      this.notifications.refreshUnreadCount();
    }
  }

  hasUnread(): boolean {
    return this.items().some((n) => !n.isRead);
  }

  @HostListener('document:click')
  onDocClick(): void {
    this.open.set(false);
  }

  toggle(event: Event): void {
    event.stopPropagation();
    const next = !this.open();
    this.open.set(next);
    if (next) {
      this.load();
    }
  }

  load(): void {
    this.loading.set(true);
    this.notifications.list(1, 20).subscribe({
      next: (res) => {
        this.items.set(res.items);
        this.loading.set(false);
        this.notifications.unreadCount.set(res.items.filter((n) => !n.isRead).length);
      },
      error: () => {
        this.items.set([]);
        this.loading.set(false);
      },
    });
  }

  markAll(): void {
    this.notifications.markAllRead().subscribe({
      next: () => {
        this.items.update((list) => list.map((n) => ({ ...n, isRead: true })));
      },
    });
  }

  openNotification(n: AppNotification): void {
    if (!n.isRead) {
      this.notifications.markRead(n.id).subscribe({
        next: () => {
          this.items.update((list) =>
            list.map((item) => (item.id === n.id ? { ...item, isRead: true } : item))
          );
        },
      });
    }

    this.open.set(false);
    this.navigateFor(n);
  }

  private navigateFor(n: AppNotification): void {
    switch (n.type) {
      case NotificationType.NewMessage:
        if (n.referenceId) {
          this.router.navigate(['/messages'], { queryParams: { id: n.referenceId } });
        } else {
          this.router.navigate(['/messages']);
        }
        break;
      case NotificationType.NewOffer:
      case NotificationType.CounterOffer:
      case NotificationType.OfferAccepted:
      case NotificationType.OfferRejected:
        this.router.navigate(['/profile/offers']);
        break;
      case NotificationType.TransactionUpdated:
        this.router.navigate(['/profile']);
        break;
      default:
        break;
    }
  }
}
