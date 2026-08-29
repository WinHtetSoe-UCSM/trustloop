import { Component, OnInit, inject, signal } from '@angular/core';
import { DatePipe, DecimalPipe } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { ButtonComponent } from '../../shared/ui/button/button.component';
import { InputComponent } from '../../shared/ui/input/input.component';
import { BadgeComponent } from '../../shared/ui/badge/badge.component';
import { LoadingSpinnerComponent } from '../../shared/ui/loading-spinner/loading-spinner.component';
import { AdminService } from '../../core/services/admin.service';
import { ToastService } from '../../core/services/toast.service';
import {
  AdminAiUsage,
  AdminDashboard,
  AdminProductItem,
  AdminReportItem,
  AdminUserItem,
} from '../../core/models/admin.model';
import { formatMmk } from '../../core/utils/format-mmk';

const PRODUCT_STATUS: Record<number, string> = {
  0: 'Active',
  1: 'Reserved',
  2: 'Sold',
  3: 'Hidden',
  4: 'UnderReview',
  5: 'Removed',
};

const REPORT_STATUS: Record<number, string> = {
  0: 'Pending',
  1: 'Reviewing',
  2: 'Resolved',
  3: 'Dismissed',
};

@Component({
  selector: 'app-admin',
  standalone: true,
  imports: [
    DatePipe,
    DecimalPipe,
    FormsModule,
    RouterLink,
    ButtonComponent,
    InputComponent,
    BadgeComponent,
    LoadingSpinnerComponent,
  ],
  template: `
    <div class="space-y-8">
      <div class="flex flex-wrap items-end justify-between gap-3">
        <div>
          <h2 class="font-display text-2xl font-bold text-charcoal">TrustLoop Admin</h2>
          <p class="text-sm text-slate-500">Moderation, trust & safety, and marketplace health.</p>
        </div>
        <a routerLink="/" class="text-sm font-medium text-primary hover:underline">Back to marketplace</a>
      </div>

      @if (loading()) {
        <app-loading-spinner label="Loading dashboard..." />
      } @else if (dash()) {
        @if (dash(); as d) {
        <div class="grid gap-3 sm:grid-cols-2 lg:grid-cols-4">
          <div class="rounded-2xl bg-white p-4 shadow-card">
            <p class="text-xs uppercase tracking-wide text-slate-500">Users</p>
            <p class="mt-1 text-2xl font-semibold text-charcoal">{{ d.usersCount }}</p>
            <p class="text-xs text-slate-500">{{ d.suspendedUsersCount }} suspended</p>
          </div>
          <div class="rounded-2xl bg-white p-4 shadow-card">
            <p class="text-xs uppercase tracking-wide text-slate-500">Products</p>
            <p class="mt-1 text-2xl font-semibold text-charcoal">{{ d.productsCount }}</p>
            <p class="text-xs text-slate-500">{{ d.activeProductsCount }} active · {{ d.hiddenProductsCount }} moderated</p>
          </div>
          <div class="rounded-2xl bg-white p-4 shadow-card">
            <p class="text-xs uppercase tracking-wide text-slate-500">Reports</p>
            <p class="mt-1 text-2xl font-semibold text-charcoal">{{ d.pendingReportsCount }}</p>
            <p class="text-xs text-slate-500">Pending / reviewing</p>
          </div>
          <div class="rounded-2xl bg-white p-4 shadow-card">
            <p class="text-xs uppercase tracking-wide text-slate-500">AI (24h)</p>
            <p class="mt-1 text-2xl font-semibold text-charcoal">{{ d.aiRequestsLast24h }}</p>
            <p class="text-xs text-slate-500">{{ d.aiFailuresLast24h }} failures</p>
          </div>
        </div>

        <div class="grid gap-3 sm:grid-cols-3">
          <div class="rounded-2xl bg-white p-4 shadow-card text-sm text-slate-600">
            Transactions: {{ d.completedTransactionsCount }}/{{ d.transactionsCount }} completed
          </div>
          <div class="rounded-2xl bg-white p-4 shadow-card text-sm text-slate-600">
            Offers: {{ d.pendingOffersCount }} open / {{ d.offersCount }} total
          </div>
          <div class="rounded-2xl bg-white p-4 shadow-card text-sm text-slate-600">
            Reviews: {{ d.reviewsCount }}
          </div>
        </div>
        }
      }

      <section class="rounded-2xl bg-white p-5 shadow-card">
        <div class="mb-4 flex flex-wrap items-center justify-between gap-3">
          <h3 class="font-display text-lg font-semibold text-charcoal">Users</h3>
          <div class="flex gap-2">
            <input
              class="rounded-xl border border-slate-200 px-3 py-2 text-sm"
              placeholder="Search users"
              [(ngModel)]="userSearch"
              (keyup.enter)="loadUsers()"
            />
            <app-button type="button" size="sm" (click)="loadUsers()">Search</app-button>
          </div>
        </div>
        <div class="overflow-x-auto">
          <table class="min-w-full text-left text-sm">
            <thead class="text-xs uppercase text-slate-500">
              <tr>
                <th class="py-2 pr-3">User</th>
                <th class="py-2 pr-3">Trust</th>
                <th class="py-2 pr-3">Listings</th>
                <th class="py-2 pr-3">Status</th>
                <th class="py-2">Actions</th>
              </tr>
            </thead>
            <tbody>
              @for (u of users(); track u.id) {
                <tr class="border-t border-slate-100">
                  <td class="py-3 pr-3">
                    <p class="font-medium text-charcoal">{{ u.name }}</p>
                    <p class="text-xs text-slate-500">{{ u.email }}</p>
                  </td>
                  <td class="py-3 pr-3">{{ u.trustScore | number: '1.0-0' }}</td>
                  <td class="py-3 pr-3">{{ u.listingsCount }}</td>
                  <td class="py-3 pr-3">
                    @if (u.isSuspended) {
                      <app-badge variant="danger">Suspended</app-badge>
                    } @else {
                      <app-badge variant="success">Active</app-badge>
                    }
                  </td>
                  <td class="py-3">
                    @if (u.isSuspended) {
                      <app-button type="button" size="sm" variant="secondary" (click)="unsuspend(u)">
                        Unsuspend
                      </app-button>
                    } @else if (!u.roles.includes('Admin')) {
                      <app-button type="button" size="sm" variant="secondary" (click)="suspend(u)">
                        Suspend
                      </app-button>
                    }
                  </td>
                </tr>
              }
            </tbody>
          </table>
        </div>
      </section>

      <section class="rounded-2xl bg-white p-5 shadow-card">
        <div class="mb-4 flex flex-wrap items-center justify-between gap-3">
          <h3 class="font-display text-lg font-semibold text-charcoal">Products</h3>
          <div class="flex gap-2">
            <input
              class="rounded-xl border border-slate-200 px-3 py-2 text-sm"
              placeholder="Search listings"
              [(ngModel)]="productSearch"
              (keyup.enter)="loadProducts()"
            />
            <app-button type="button" size="sm" (click)="loadProducts()">Search</app-button>
          </div>
        </div>
        <div class="space-y-3">
          @for (p of products(); track p.id) {
            <div class="flex flex-wrap items-center justify-between gap-3 border-t border-slate-100 pt-3">
              <div>
                <a [routerLink]="['/products', p.id]" class="font-medium text-primary hover:underline">{{
                  p.title
                }}</a>
                <p class="text-xs text-slate-500">
                  {{ formatPrice(p.price) }} · {{ p.sellerName }} · {{ statusLabel(p.status) }} ·
                  {{ p.reportCount }} reports
                </p>
              </div>
              <div class="flex flex-wrap gap-2">
                <app-button type="button" size="sm" variant="secondary" (click)="setProductStatus(p, 4)"
                  >Under review</app-button
                >
                <app-button type="button" size="sm" variant="secondary" (click)="setProductStatus(p, 3)"
                  >Hide</app-button
                >
                <app-button type="button" size="sm" variant="secondary" (click)="setProductStatus(p, 0)"
                  >Restore</app-button
                >
                <app-button type="button" size="sm" variant="ghost" (click)="setProductStatus(p, 5)"
                  >Remove</app-button
                >
              </div>
            </div>
          }
        </div>
      </section>

      <section class="rounded-2xl bg-white p-5 shadow-card">
        <h3 class="mb-4 font-display text-lg font-semibold text-charcoal">Pending Reports</h3>
        <div class="space-y-3">
          @for (r of reports(); track r.id) {
            <div class="rounded-xl border border-slate-100 p-4">
              <div class="flex flex-wrap items-start justify-between gap-3">
                <div>
                  <p class="font-medium text-charcoal">
                    {{ r.reason }} · {{ reportStatus(r.status) }}
                  </p>
                  <p class="mt-1 text-sm text-slate-600">
                    Reporter: {{ r.reporterName }}
                    @if (r.productTitle) {
                      · Product: {{ r.productTitle }}
                    }
                    @if (r.reportedUserName) {
                      · User: {{ r.reportedUserName }}
                    }
                  </p>
                  @if (r.description) {
                    <p class="mt-2 text-sm text-slate-500">{{ r.description }}</p>
                  }
                  <p class="mt-1 text-xs text-slate-400">{{ r.createdAt | date: 'medium' }}</p>
                </div>
                <div class="flex flex-wrap gap-2">
                  <app-button type="button" size="sm" variant="secondary" (click)="setReport(r, 1)"
                    >Review</app-button
                  >
                  <app-button type="button" size="sm" (click)="setReport(r, 2)">Resolve</app-button>
                  <app-button type="button" size="sm" variant="ghost" (click)="setReport(r, 3)"
                    >Dismiss</app-button
                  >
                </div>
              </div>
            </div>
          } @empty {
            <p class="text-sm text-slate-500">No pending reports.</p>
          }
        </div>
      </section>

      @if (ai(); as usage) {
        <section class="rounded-2xl bg-white p-5 shadow-card">
          <h3 class="mb-2 font-display text-lg font-semibold text-charcoal">AI Usage (7 days)</h3>
          <p class="text-sm text-slate-600">
            {{ usage.totalRequests }} requests · {{ usage.successCount }} ok · {{ usage.failureCount }} failed · avg
            {{ usage.averageDurationMs | number: '1.0-0' }} ms
          </p>
          <ul class="mt-3 space-y-1 text-sm text-slate-600">
            @for (f of usage.byFeature; track f.feature) {
              <li>{{ f.feature }}: {{ f.count }} ({{ f.failures }} failures)</li>
            }
          </ul>
        </section>
      }
    </div>
  `,
})
export class AdminComponent implements OnInit {
  private readonly admin = inject(AdminService);
  private readonly toast = inject(ToastService);

  loading = signal(true);
  dash = signal<AdminDashboard | null>(null);
  users = signal<AdminUserItem[]>([]);
  products = signal<AdminProductItem[]>([]);
  reports = signal<AdminReportItem[]>([]);
  ai = signal<AdminAiUsage | null>(null);

  userSearch = '';
  productSearch = '';

  ngOnInit(): void {
    this.admin.dashboard().subscribe({
      next: (d) => {
        this.dash.set(d);
        this.loading.set(false);
      },
      error: () => {
        this.loading.set(false);
        this.toast.error('Could not load admin dashboard.');
      },
    });
    this.loadUsers();
    this.loadProducts();
    this.loadReports();
    this.admin.aiUsage().subscribe({ next: (u) => this.ai.set(u) });
  }

  loadUsers(): void {
    this.admin.users(this.userSearch).subscribe({
      next: (p) => this.users.set(p.items),
      error: () => this.toast.error('Could not load users.'),
    });
  }

  loadProducts(): void {
    this.admin.products(this.productSearch).subscribe({
      next: (p) => this.products.set(p.items),
      error: () => this.toast.error('Could not load products.'),
    });
  }

  loadReports(): void {
    this.admin.reports().subscribe({
      next: (p) =>
        this.reports.set(
          p.items.filter((r) => r.status === 0 || r.status === 1)
        ),
      error: () => this.toast.error('Could not load reports.'),
    });
  }

  suspend(u: AdminUserItem): void {
    this.admin.suspend(u.id, 'Suspended by admin').subscribe({
      next: () => {
        this.toast.success('User suspended.');
        this.loadUsers();
      },
      error: (e) => this.toast.error(e?.error?.message ?? 'Suspend failed.'),
    });
  }

  unsuspend(u: AdminUserItem): void {
    this.admin.unsuspend(u.id).subscribe({
      next: () => {
        this.toast.success('User unsuspended.');
        this.loadUsers();
      },
      error: () => this.toast.error('Unsuspend failed.'),
    });
  }

  setProductStatus(p: AdminProductItem, status: number): void {
    this.admin.moderateProduct(p.id, status).subscribe({
      next: () => {
        this.toast.success(`Product set to ${this.statusLabel(status)}.`);
        this.loadProducts();
      },
      error: (e) => this.toast.error(e?.error?.message ?? 'Moderation failed.'),
    });
  }

  setReport(r: AdminReportItem, status: number): void {
    this.admin.moderateReport(r.id, status).subscribe({
      next: () => {
        this.toast.success(`Report ${this.reportStatus(status)}.`);
        this.loadReports();
        this.admin.dashboard().subscribe({ next: (d) => this.dash.set(d) });
      },
      error: (e) => this.toast.error(e?.error?.message ?? 'Report update failed.'),
    });
  }

  statusLabel(s: number): string {
    return PRODUCT_STATUS[s] ?? String(s);
  }

  reportStatus(s: number): string {
    return REPORT_STATUS[s] ?? String(s);
  }

  formatPrice(v: number): string {
    return formatMmk(v);
  }
}
