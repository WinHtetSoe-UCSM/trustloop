import { Component, OnInit, computed, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { NotificationDropdownComponent } from '../../shared/components/notification-dropdown/notification-dropdown.component';
import { AuthService } from '../../core/services/auth.service';
import { NotificationService } from '../../core/services/notification.service';

@Component({
  selector: 'app-main-layout',
  standalone: true,
  imports: [
    RouterOutlet,
    RouterLink,
    RouterLinkActive,
    LucideAngularModule,
    NotificationDropdownComponent,
  ],
  template: `
    <div class="flex min-h-screen flex-col">
      <header class="sticky top-0 z-40 border-b border-slate-200/80 bg-white/90 backdrop-blur-md">
        <div class="tl-container flex h-16 items-center justify-between gap-4">
          <a routerLink="/" class="font-display text-xl font-bold text-primary">TrustLoop</a>

          <nav class="hidden items-center gap-1 md:flex">
            <a
              routerLink="/"
              routerLinkActive="bg-primary/10 text-primary"
              [routerLinkActiveOptions]="{ exact: true }"
              class="rounded-lg px-3 py-2 text-sm font-medium text-slate-600 hover:bg-slate-100 hover:text-charcoal"
            >
              Home
            </a>
            <a
              routerLink="/products"
              routerLinkActive="bg-primary/10 text-primary"
              class="rounded-lg px-3 py-2 text-sm font-medium text-slate-600 hover:bg-slate-100 hover:text-charcoal"
            >
              Browse
            </a>
            <a
              routerLink="/categories"
              routerLinkActive="bg-primary/10 text-primary"
              class="rounded-lg px-3 py-2 text-sm font-medium text-slate-600 hover:bg-slate-100 hover:text-charcoal"
            >
              Categories
            </a>
            <a
              routerLink="/ai/assistant"
              routerLinkActive="bg-primary/10 text-primary"
              class="rounded-lg px-3 py-2 text-sm font-medium text-slate-600 hover:bg-slate-100 hover:text-charcoal"
            >
              AI Assistant
            </a>
            @if (isAdmin()) {
              <a
                routerLink="/admin"
                routerLinkActive="bg-primary/10 text-primary"
                class="rounded-lg px-3 py-2 text-sm font-medium text-slate-600 hover:bg-slate-100 hover:text-charcoal"
              >
                Admin
              </a>
            }
          </nav>

          <div class="hidden items-center gap-2 md:flex">
            <a
              routerLink="/sell"
              class="inline-flex items-center gap-2 rounded-xl bg-accent px-4 py-2 text-sm font-semibold text-white shadow-sm hover:bg-accent-600"
            >
              <lucide-icon name="plus" [size]="16" />
              Sell an Item
            </a>
            <app-notification-dropdown />
            <a
              routerLink="/messages"
              routerLinkActive="text-primary"
              class="rounded-lg p-2 text-slate-600 hover:bg-slate-100"
              aria-label="Messages"
            >
              <lucide-icon name="message-circle" [size]="20" />
            </a>
            <a
              routerLink="/favorites"
              routerLinkActive="text-primary"
              class="rounded-lg p-2 text-slate-600 hover:bg-slate-100"
              aria-label="Favorites"
            >
              <lucide-icon name="heart" [size]="20" />
            </a>
            <a
              routerLink="/profile"
              routerLinkActive="text-primary"
              class="rounded-lg p-2 text-slate-600 hover:bg-slate-100"
              aria-label="Profile"
            >
              <lucide-icon name="user" [size]="20" />
            </a>
          </div>
        </div>
      </header>

      <main class="flex-1 pb-20 md:pb-8">
        <router-outlet />
      </main>

      <nav class="fixed bottom-0 left-0 right-0 z-40 border-t border-slate-200 bg-white shadow-nav md:hidden">
        <div class="mx-auto grid max-w-lg grid-cols-5 items-end px-2 pb-safe pt-2">
          <a
            routerLink="/"
            routerLinkActive="text-primary"
            [routerLinkActiveOptions]="{ exact: true }"
            class="flex flex-col items-center gap-1 py-2 text-xs text-slate-500"
          >
            <lucide-icon name="home" [size]="22" />
            Home
          </a>
          <a
            routerLink="/products"
            routerLinkActive="text-primary"
            class="flex flex-col items-center gap-1 py-2 text-xs text-slate-500"
          >
            <lucide-icon name="search" [size]="22" />
            Search
          </a>
          <a
            routerLink="/sell"
            class="-mt-5 flex flex-col items-center"
            aria-label="Sell"
          >
            <span class="flex h-14 w-14 items-center justify-center rounded-full bg-accent text-white shadow-elevated">
              <lucide-icon name="plus" [size]="24" />
            </span>
            <span class="mt-1 text-xs font-medium text-accent-700">Sell</span>
          </a>
          <a
            routerLink="/messages"
            routerLinkActive="text-primary"
            class="flex flex-col items-center gap-1 py-2 text-xs text-slate-500"
          >
            <lucide-icon name="message-circle" [size]="22" />
            Messages
          </a>
          <a
            routerLink="/profile"
            routerLinkActive="text-primary"
            class="flex flex-col items-center gap-1 py-2 text-xs text-slate-500"
          >
            <lucide-icon name="user" [size]="22" />
            Profile
          </a>
        </div>
      </nav>

      <a
        routerLink="/ai/assistant"
        class="fixed bottom-24 right-4 z-30 inline-flex items-center gap-2 rounded-full bg-primary px-4 py-3 text-sm font-semibold text-white shadow-elevated hover:bg-primary-600 md:bottom-8"
        aria-label="Open TrustLoop AI"
      >
        <lucide-icon name="sparkles" [size]="16" />
        AI
      </a>
    </div>
  `,
})
export class MainLayoutComponent implements OnInit {
  private readonly auth = inject(AuthService);
  private readonly notifications = inject(NotificationService);

  readonly isAdmin = computed(() => (this.auth.currentUser()?.roles ?? []).includes('Admin'));

  ngOnInit(): void {
    if (this.auth.isAuthenticated()) {
      this.notifications.refreshUnreadCount();
    }
  }
}
