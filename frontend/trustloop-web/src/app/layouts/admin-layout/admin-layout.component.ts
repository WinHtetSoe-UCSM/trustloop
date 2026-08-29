import { Component, computed, inject } from '@angular/core';
import { RouterLink, RouterOutlet } from '@angular/router';
import { LucideAngularModule } from 'lucide-angular';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-admin-layout',
  standalone: true,
  imports: [RouterOutlet, RouterLink, LucideAngularModule],
  template: `
    <div class="min-h-screen bg-slate-100">
      <header class="border-b border-slate-200 bg-white">
        <div class="mx-auto flex max-w-6xl items-center justify-between gap-4 px-6 py-4">
          <div class="flex items-center gap-3">
            <a routerLink="/admin" class="font-display text-lg font-semibold text-charcoal">
              TrustLoop Admin
            </a>
            <span class="hidden text-sm text-slate-400 sm:inline">Moderation console</span>
          </div>
          <div class="flex items-center gap-3 text-sm">
            @if (adminName()) {
              <span class="hidden text-slate-500 sm:inline">{{ adminName() }}</span>
            }
            <a
              routerLink="/"
              class="inline-flex items-center gap-1 rounded-lg px-3 py-1.5 font-medium text-primary hover:bg-primary/5"
            >
              <lucide-icon name="home" [size]="16" />
              Marketplace
            </a>
          </div>
        </div>
      </header>
      <main class="mx-auto max-w-6xl p-6">
        <router-outlet />
      </main>
    </div>
  `,
})
export class AdminLayoutComponent {
  private readonly auth = inject(AuthService);
  readonly adminName = computed(() => this.auth.currentUser()?.name ?? null);
}
