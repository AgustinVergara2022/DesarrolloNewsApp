import { AuthService, ConfigStateService } from '@abp/ng.core';
import { Component, OnInit } from '@angular/core';
import { ApiStatsDto } from '../proxy/stats/models';
import { StatsService } from '../proxy/stats/stats.service';

interface HomeLink {
  path: string;
  title: string;
  description: string;
  icon: string;
}

@Component({
  selector: 'app-home',
  templateUrl: './home.component.html',
  styleUrls: ['./home.component.scss'],
})
export class HomeComponent implements OnInit {
  stats: ApiStatsDto | null = null;

  links: HomeLink[] = [
    {
      path: '/news-search',
      title: 'Noticias',
      description: 'Buscá noticias por palabra clave y guardá las que te interesen.',
      icon: 'search',
    },
    {
      path: '/reading-lists',
      title: 'Listas de lectura',
      description: 'Organizá las noticias en listas propias y volvé a verlas cuando quieras.',
      icon: 'bookmarks',
    },
    {
      path: '/alerts',
      title: 'Alertas',
      description: 'Recibí un correo cuando aparezcan novedades sobre tus temas.',
      icon: 'notifications_active',
    },
    {
      path: '/stats',
      title: 'Estadísticas',
      description: 'Consultá cuántas consultas, alertas y notificaciones hay en la aplicación.',
      icon: 'bar_chart',
    },
  ];

  get hasLoggedIn(): boolean {
    return this.authService.isAuthenticated;
  }

  get userName(): string {
    return this.config.getDeep('currentUser.userName') ?? '';
  }

  constructor(
    private authService: AuthService,
    private config: ConfigStateService,
    private statsService: StatsService
  ) {}

  ngOnInit(): void {
    if (this.hasLoggedIn) {
      this.statsService.getStats().subscribe(result => (this.stats = result));
    }
  }

  login() {
    this.authService.navigateToLogin();
  }
}