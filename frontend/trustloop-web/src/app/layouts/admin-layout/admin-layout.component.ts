import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';

@Component({
  selector: 'app-admin-layout',
  standalone: true,
  imports: [RouterOutlet],
  template: `
    <div class="min-h-screen bg-slate-100">
      <header class="border-b border-slate-200 bg-white px-6 py-4">
        <h1 class="font-display text-lg font-semibold text-charcoal">TrustLoop Admin</h1>
      </header>
      <main class="p-6">
        <router-outlet />
      </main>
    </div>
  `,
})
export class AdminLayoutComponent {}
