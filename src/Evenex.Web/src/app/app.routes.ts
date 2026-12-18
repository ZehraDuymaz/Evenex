import { Routes } from '@angular/router';
import { AuthLayout } from './layouts/auth-layout/auth-layout';
import { Login } from './features/auth/login/login';
import { Signup } from './features/auth/signup/signup';
import { DashboardLayout } from './layouts/dashboard-layout/dashboard-layout';
import { DashboardHome } from './features/organizer/dashboard-home/dashboard-home';
import { Venues } from './features/organizer/venues/venues';
import { Events } from './features/organizer/events/events';
import { Settings } from './features/organizer/settings/settings';

import { CreateVenue } from './features/organizer/create-venue/create-venue';
import { CreateEvent } from './features/organizer/create-event/create-event';
import { EditEvent } from './features/organizer/edit-event/edit-event';
import { VenueSections } from './features/organizer/venue-sections/venue-sections';
import { EventSections } from './features/organizer/event-sections/event-sections';
import { Home } from './features/attendee/home/home';
import { EventDetail } from './features/attendee/event-detail/event-detail';
import { authGuard } from './core/guards/auth.guard';
import { roleGuard } from './core/guards/role.guard';
import { OrganizerApply } from './features/organizer/organizer-apply/organizer-apply';
import { Applications } from './features/admin/applications/applications';

// Mekan/etkinlik sayfaları sadece Organizer ve Admin'e açık. Normal kullanıcı "Organizatör Ol" sayfasına gider.
const organizerOnly = [roleGuard(['Organizer', 'Admin'], '/admin/apply')];
// Başvuru inceleme sadece Admin'e açık
const adminOnly = [roleGuard(['Admin'], '/admin/dashboard')];

export const routes: Routes = [
  { path: '', component: Home, pathMatch: 'full' },
  // Herkese açık etkinlik sayfası (giriş gerekmez)
  { path: 'events/:id', component: EventDetail },
  {
    path: 'auth',
    component: AuthLayout,
    children: [
      { path: 'login', component: Login },
      { path: 'signup', component: Signup },
      { path: '', redirectTo: 'login', pathMatch: 'full' }
    ]
  },
  {
    path: 'admin',
    component: DashboardLayout,
    // Yönetim paneline sadece giriş yapmış kullanıcılar girebilir (alt sayfalar da dahil)
    canActivate: [authGuard],
    children: [
      { path: 'dashboard', component: DashboardHome },
      { path: 'venues', component: Venues, canActivate: organizerOnly },
      { path: 'venues/create', component: CreateVenue, canActivate: organizerOnly },
      // :id = hash'li mekân id'si, sayfa içinde ActivatedRoute ile okunuyor
      { path: 'venues/:id/sections', component: VenueSections, canActivate: organizerOnly },
      { path: 'events', component: Events, canActivate: organizerOnly },
      { path: 'events/create', component: CreateEvent, canActivate: organizerOnly },
      { path: 'events/:id/sections', component: EventSections, canActivate: organizerOnly },
      { path: 'events/:id/edit', component: EditEvent, canActivate: organizerOnly },
      { path: 'apply', component: OrganizerApply },
      { path: 'applications', component: Applications, canActivate: adminOnly },
      { path: 'settings', component: Settings },
      { path: '', redirectTo: 'dashboard', pathMatch: 'full' }
    ]
  },
  { path: '**', redirectTo: '' }
];
