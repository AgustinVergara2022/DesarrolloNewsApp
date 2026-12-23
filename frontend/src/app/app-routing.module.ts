import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { AuthGuard } from '@abp/ng.core';

const routes: Routes = [
  {
    path: '',
    pathMatch: 'full',
    loadChildren: () => import('./home/home.module').then(m => m.HomeModule),
  },
  {
    path: 'account',
    loadChildren: () => import('@abp/ng.account').then(m => m.AccountModule.forLazy()),
  },
  {
    path: 'identity',
    loadChildren: () => import('@abp/ng.identity').then(m => m.IdentityModule.forLazy()),
  },
  {
    path: 'tenant-management',
    loadChildren: () =>
      import('@abp/ng.tenant-management').then(m => m.TenantManagementModule.forLazy()),
  },
  {
    path: 'setting-management',
    loadChildren: () =>
      import('@abp/ng.setting-management').then(m => m.SettingManagementModule.forLazy()),
  },
  {
    path: 'news-search',
    loadChildren: () => import('./news-search/news-search.module').then(m => m.NewsSearchModule),
  },
  {
    path: 'reading-lists',
    canActivate: [AuthGuard],
    loadChildren: () =>
      import('./reading-lists/reading-lists.module').then(m => m.ReadingListsModule),
  },
  {
    path: 'alerts',
    canActivate: [AuthGuard],
    loadChildren: () => import('./alerts/alerts.module').then(m => m.AlertsModule),
  },
  {
    path: 'stats',
    canActivate: [AuthGuard],
    loadChildren: () => import('./stats/stats.module').then(m => m.StatsModule),
  },
  {
    path: 'notifications',
    canActivate: [AuthGuard],
    loadChildren: () =>
      import('./notifications/notifications.module').then(m => m.NotificationsModule),
  },
];

@NgModule({
  imports: [RouterModule.forRoot(routes, {})],
  exports: [RouterModule],
})
export class AppRoutingModule {}