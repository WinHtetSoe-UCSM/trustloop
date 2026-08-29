import { Component } from '@angular/core';
import { EmptyStateComponent } from '../../shared/ui/empty-state/empty-state.component';

@Component({
  selector: 'app-messages',
  standalone: true,
  imports: [EmptyStateComponent],
  template: `
    <section class="tl-container py-8">
      <h1 class="font-display text-3xl font-bold text-charcoal">Messages</h1>
      <p class="mt-2 text-slate-500">Chat with buyers and sellers.</p>
      <app-empty-state
        class="mt-8 block"
        title="No conversations yet"
        description="When you message a seller or receive an inquiry, it will appear here."

      />
    </section>
  `,
})
export class MessagesComponent {}
