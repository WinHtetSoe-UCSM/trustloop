import { Routes } from '@angular/router';
import { SellComponent } from './sell.component';

export const SELL_ROUTES: Routes = [
  { path: '', component: SellComponent },
  {
    path: 'edit/:id',
    loadComponent: () =>
      import('./edit-product.component').then((m) => m.EditProductComponent),
  },
];
