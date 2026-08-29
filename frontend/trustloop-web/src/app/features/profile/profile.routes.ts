import { Routes } from '@angular/router';
import { ProfileComponent } from './profile.component';
import { ProfileOffersComponent } from './profile-offers.component';

export const PROFILE_ROUTES: Routes = [
  { path: '', component: ProfileComponent },
  { path: 'offers', component: ProfileOffersComponent },
];
