import { Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { CardComponent } from '../../../shared/ui/card/card.component';
import { InputComponent } from '../../../shared/ui/input/input.component';
import { ButtonComponent } from '../../../shared/ui/button/button.component';
import { LoadingSpinnerComponent } from '../../../shared/ui/loading-spinner/loading-spinner.component';
import { AuthService } from '../../../core/services/auth.service';
import { ToastService } from '../../../core/services/toast.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [
    ReactiveFormsModule,
    RouterLink,
    CardComponent,
    InputComponent,
    ButtonComponent,
    LoadingSpinnerComponent,
  ],
  template: `
    <app-card title="Create account" subtitle="Join TrustLoop and start buying or selling">
      @if (loading()) {
        <app-loading-spinner label="Creating account..." />
      } @else {
        <form [formGroup]="form" (ngSubmit)="onSubmit()" class="space-y-4">
          <app-input label="Full name" type="text" formControlName="name" placeholder="Jane Doe" />
          <app-input label="Email" type="email" formControlName="email" placeholder="you@example.com" />
          <app-input label="Password" type="password" formControlName="password" placeholder="••••••••" />
          <app-button type="submit" [fullWidth]="true" [disabled]="form.invalid">Create Account</app-button>
        </form>
        <p class="mt-6 text-center text-sm text-slate-500">
          Already have an account?
          <a routerLink="/login" class="font-medium text-primary hover:underline">Sign in</a>
        </p>
      }
    </app-card>
  `,
})
export class RegisterComponent {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly toast = inject(ToastService);
  private readonly router = inject(Router);

  readonly loading = signal(false);

  readonly form = this.fb.nonNullable.group({
    name: ['', [Validators.required, Validators.minLength(2)]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(6)]],
  });

  onSubmit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading.set(true);
    this.auth.register(this.form.getRawValue()).subscribe({
      next: () => {
        this.toast.success('Account created successfully!');
        this.router.navigate(['/']);
      },
      error: (err) => {
        const message = err?.error?.message ?? 'Registration failed. Please try again.';
        this.toast.error(message);
        this.loading.set(false);
      },
      complete: () => this.loading.set(false),
    });
  }
}
