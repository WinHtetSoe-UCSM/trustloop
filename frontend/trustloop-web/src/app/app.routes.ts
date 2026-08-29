import { Routes } from '@angular/router';
import { authGuard } from './core/guards/auth.guard';
import { adminGuard } from './core/guards/admin.guard';

export const routes: Routes = [
  {
    path: '',
    loadComponent: () =>
      import('./layouts/main-layout/main-layout.component').then((m) => m.MainLayoutComponent),
    children: [
      {
        path: '',
        loadChildren: () => import('./features/home/home.routes').then((m) => m.HOME_ROUTES),
      },
      {
        path: 'products',
        children: [
          {
            path: '',
            loadChildren: () =>
              import('./features/products/product-list/product-list.routes').then(
                (m) => m.PRODUCT_LIST_ROUTES
              ),
          },
          {
            path: ':id',
            loadChildren: () =>
              import('./features/products/product-detail/product-detail.routes').then(
                (m) => m.PRODUCT_DETAIL_ROUTES
              ),
          },
        ],
      },
      {
        path: 'categories',
        loadChildren: () =>
          import('./features/categories/categories.routes').then((m) => m.CATEGORIES_ROUTES),
      },
      {
        path: 'sell',
        canActivate: [authGuard],
        loadChildren: () => import('./features/seller/sell/sell.routes').then((m) => m.SELL_ROUTES),
      },
      {
        path: 'favorites',
        canActivate: [authGuard],
        loadChildren: () =>
          import('./features/favorites/favorites.routes').then((m) => m.FAVORITES_ROUTES),
      },
      {
        path: 'messages',
        canActivate: [authGuard],
        loadChildren: () =>
          import('./features/messages/messages.routes').then((m) => m.MESSAGES_ROUTES),
      },
      {
        path: 'profile',
        canActivate: [authGuard],
        loadChildren: () =>
          import('./features/profile/profile.routes').then((m) => m.PROFILE_ROUTES),
      },
      {
        path: 'users/:id',
        loadChildren: () =>
          import('./features/users/user-profile.routes').then((m) => m.USER_PROFILE_ROUTES),
      },
      {
        path: 'ai/assistant',
        loadChildren: () =>
          import('./features/ai/assistant/assistant.routes').then((m) => m.ASSISTANT_ROUTES),
      },
      {
        path: 'ai/price-estimator',
        loadChildren: () =>
          import('./features/ai/price-estimator/price-estimator.routes').then(
            (m) => m.PRICE_ESTIMATOR_ROUTES
          ),
      },
      {
        path: 'seller/dashboard',
        canActivate: [authGuard],
        loadChildren: () =>
          import('./features/seller/dashboard/dashboard.routes').then((m) => m.SELLER_DASHBOARD_ROUTES),
      },
      {
        path: 'seller/offers',
        canActivate: [authGuard],
        loadChildren: () =>
          import('./features/seller/offers/seller-offers.routes').then((m) => m.SELLER_OFFERS_ROUTES),
      },
    ],
  },
  {
    path: '',
    loadComponent: () =>
      import('./layouts/auth-layout/auth-layout.component').then((m) => m.AuthLayoutComponent),
    children: [
      {
        path: 'login',
        loadChildren: () => import('./features/auth/login/login.routes').then((m) => m.LOGIN_ROUTES),
      },
      {
        path: 'register',
        loadChildren: () =>
          import('./features/auth/register/register.routes').then((m) => m.REGISTER_ROUTES),
      },
    ],
  },
  {
    path: 'admin',
    canActivate: [adminGuard],
    loadComponent: () =>
      import('./layouts/admin-layout/admin-layout.component').then((m) => m.AdminLayoutComponent),
    children: [
      {
        path: '',
        loadChildren: () => import('./features/admin/admin.routes').then((m) => m.ADMIN_ROUTES),
      },
    ],
  },
  { path: '**', redirectTo: '' },
];
