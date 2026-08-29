import { Component, inject } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
import { CardComponent } from '../../shared/ui/card/card.component';
import { AvatarComponent } from '../../shared/ui/avatar/avatar.component';
import { ButtonComponent } from '../../shared/ui/button/button.component';
import { AuthService } from '../../core/services/auth.service';

@Component({
  selector: 'app-profile',
  standalone: true,
  imports: [RouterLink, CardComponent, AvatarComponent, ButtonComponent],
  template: `
    <section class="tl-container py-8">
      <h1 class="font-display text-3xl font-bold text-charcoal">Profile</h1>

      <app-card class="mt-8 block" title="Your Account">
        <div class="flex items-center gap-4">
          <app-avatar [name]="displayName" size="lg" />
          <div>
            <p class="font-semibold text-charcoal">{{ displayName }}</p>
            <p class="text-sm text-slate-500">{{ email }}</p>
          </div>
        </div>

        <div class="mt-6 flex flex-wrap gap-3">
          <a routerLink="/seller/dashboard">
            <app-button variant="secondary">Seller Dashboard</app-button>
          </a>
          <app-button variant="ghost" (click)="logout()">Sign Out</app-button>
        </div>
      </app-card>
    </section>
  `,
})
export class ProfileComponent {
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);

  get displayName(): string {
    return this.auth.currentUser()?.name ?? 'TrustLoop User';
  }

  get email(): string {
    return this.auth.currentUser()?.email ?? '';
  }

  logout(): void {
    this.auth.logout();
    this.router.navigate(['/login']);
  }
}
