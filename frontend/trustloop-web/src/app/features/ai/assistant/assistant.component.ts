import { Component } from '@angular/core';
import { CardComponent } from '../../../shared/ui/card/card.component';
import { InputComponent } from '../../../shared/ui/input/input.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';

@Component({
  selector: 'app-assistant',
  standalone: true,
  imports: [CardComponent, InputComponent, ButtonComponent],
  template: `
    <section class="tl-container py-8">
      <h1 class="font-display text-3xl font-bold text-charcoal">AI Assistant</h1>
      <p class="mt-2 text-slate-500">Get help finding items, pricing, and selling tips.</p>

      <app-card class="mt-8 block" title="Ask TrustLoop AI" subtitle="Phase 2 placeholder">
        <div class="space-y-4">
          <app-input label="Your question" placeholder="What should I price my vintage camera at?" />
          <app-button>Ask AI</app-button>
        </div>
        <div class="mt-6 rounded-xl bg-slate-50 p-4 text-sm text-slate-600">
          AI responses will be powered in Phase 2. This is a UI placeholder.
        </div>
      </app-card>
    </section>
  `,
})
export class AssistantComponent {}
