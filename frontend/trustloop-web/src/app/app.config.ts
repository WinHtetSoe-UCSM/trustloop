import { ApplicationConfig, importProvidersFrom, provideZoneChangeDetection } from '@angular/core';
import { provideRouter } from '@angular/router';
import { provideHttpClient, withInterceptors } from '@angular/common/http';
import {
  LucideAngularModule,
  Home,
  Search,
  Plus,
  MessageCircle,
  User,
  Heart,
  Star,
  X,
  CheckCircle,
  AlertCircle,
  Info,
} from 'lucide-angular';

import { routes } from './app.routes';
import { authInterceptor } from './core/interceptors/auth.interceptor';

export const appConfig: ApplicationConfig = {
  providers: [
    provideZoneChangeDetection({ eventCoalescing: true }),
    provideRouter(routes),
    provideHttpClient(withInterceptors([authInterceptor])),
    importProvidersFrom(
      LucideAngularModule.pick({
        Home,
        Search,
        Plus,
        MessageCircle,
        User,
        Heart,
        Star,
        X,
        CheckCircle,
        AlertCircle,
        Info,
      })
    ),
  ],
};
