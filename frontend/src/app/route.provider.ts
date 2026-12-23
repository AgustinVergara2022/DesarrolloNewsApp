import { RoutesService, eLayoutType } from '@abp/ng.core';
import { APP_INITIALIZER } from '@angular/core';

export const APP_ROUTE_PROVIDER = [
  { provide: APP_INITIALIZER, useFactory: configureRoutes, deps: [RoutesService], multi: true },
];

function configureRoutes(routesService: RoutesService) {
  return () => {
    routesService.add([
      {
        path: '/',
        name: '::Menu:Home',
        iconClass: 'fas fa-home',
        order: 1,
        layout: eLayoutType.application,
      },
      {
        path: '/news-search',
        name: 'Noticias',
        iconClass: 'fas fa-newspaper',
        order: 2,
        layout: eLayoutType.application,
      },
      {
        path: '/reading-lists',
        name: 'Listas de lectura',
        iconClass: 'fas fa-list',
        order: 3,
        layout: eLayoutType.application,
      },
      {
        path: '/alerts',
        name: 'Alertas',
        iconClass: 'fas fa-bell',
        order: 4,
        layout: eLayoutType.application,
      },
      {
        path: '/notifications',
        name: 'Notificaciones',
        iconClass: 'fas fa-inbox',
        order: 5,
        layout: eLayoutType.application,
      },
      {
        path: '/stats',
        name: 'Estadísticas',
        iconClass: 'fas fa-chart-bar',
        order: 6,
        layout: eLayoutType.application,
      },
    ]);
  };
}