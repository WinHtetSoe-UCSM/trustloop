import { Component } from '@angular/core';
import { CardComponent } from '../../shared/ui/card/card.component';

@Component({
  selector: 'app-admin',
  standalone: true,
  imports: [CardComponent],
  template: `
    <app-card title="Admin Panel" subtitle="Phase 1 placeholder">
      <p class="text-sm text-slate-600">
        Admin tools for moderation, user management, and analytics will be built in a future phase.
      </p>
    </app-card>
  `,
})
export class AdminComponent {}
