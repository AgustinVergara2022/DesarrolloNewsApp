import { Component, OnInit } from '@angular/core';
import { FormControl, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { ConfigStateService } from '@abp/ng.core';
import { PageEvent } from '@angular/material/paginator';
import { MatSnackBar } from '@angular/material/snack-bar';
import { of } from 'rxjs';
import { finalize, switchMap } from 'rxjs/operators';
import { AlertService } from '../proxy/alert.service';
import { AlertNotificationDto } from '../proxy/alerts/models';
import { NewsExternalService } from '../proxy/news/news-external.service';
import { NewsService } from '../proxy/news/news.service';
import { NewsDto } from '../proxy/news/models';
import { ReadingListService } from '../proxy/reading-lists/reading-list.service';
import { ReadingListDto } from '../proxy/reading-lists/models';

@Component({
  selector: 'app-news-search',
  templateUrl: './news-search.component.html',
  styleUrls: ['./news-search.component.scss'],
})
export class NewsSearchComponent implements OnInit {
  query = new FormControl('', { nonNullable: true, validators: [Validators.required] });
  language = new FormControl('es', { nonNullable: true });

  languages = [
    { value: 'es', label: 'Español' },
    { value: 'en', label: 'Inglés' },
    { value: 'all', label: 'Todos' },
  ];

  // Una sola consulta a NewsAPI trae hasta 50 noticias; la paginación es local.
  fetchSize = 50;
  pageSize = 10;
  pageIndex = 0;

  news: NewsDto[] = [];
  lists: ReadingListDto[] = [];
  alerts: AlertNotificationDto[] = [];
  lastQuery = ''; // texto de la última búsqueda realizada
  loading = false;
  searched = false;
  adding = false;
  creatingAlert = false;

  constructor(
    private newsExternalService: NewsExternalService,
    private newsService: NewsService,
    private readingListService: ReadingListService,
    private alertService: AlertService,
    private config: ConfigStateService,
    private snackBar: MatSnackBar,
    private router: Router
  ) {}

  get isAuthenticated(): boolean {
    return !!this.config.getDeep('currentUser.isAuthenticated');
  }

  get canCreateAlert(): boolean {
    return this.isAuthenticated && !!this.lastQuery && !this.creatingAlert;
  }

  get pagedNews(): NewsDto[] {
    const start = this.pageIndex * this.pageSize;
    return this.news.slice(start, start + this.pageSize);
  }

  ngOnInit(): void {
    if (this.isAuthenticated) {
      this.readingListService.getList().subscribe(result => (this.lists = result));
      this.alertService.getNotifications().subscribe(result => (this.alerts = result));
    }
  }

  search(): void {
    const text = this.query.value.trim();
    if (!text) {
      return;
    }

    this.loading = true;
    this.pageIndex = 0;
    this.newsExternalService
      .searchExternal(text, this.fetchSize, this.language.value)
      .pipe(finalize(() => (this.loading = false)))
      .subscribe(result => {
        this.news = result.map(n => ({ ...n, content: this.cleanText(n.content) }));
        this.lastQuery = text;
        this.searched = true;
      });
  }

  onPage(event: PageEvent): void {
    this.pageIndex = event.pageIndex;
    window.scrollTo({ top: 0, behavior: 'smooth' });
  }

  addToList(item: NewsDto, list: ReadingListDto): void {
    this.adding = true;

    this.newsService
      .saveExternal(item)
      .pipe(
        switchMap(saved =>
          list.newsIds.includes(saved.id)
            ? of<ReadingListDto | null>(null) // ya estaba: no hace falta llamar a addNews
            : this.readingListService.addNews(list.id, saved.id)
        ),
        finalize(() => (this.adding = false))
      )
      .subscribe(updated => {
        if (!updated) {
          this.snackBar.open(`Esa noticia ya estaba en "${list.name}"`, 'Cerrar', { duration: 3000 });
          return;
        }

        // Mantener actualizada la copia local de las listas
        this.lists = this.lists.map(l => (l.id === updated.id ? updated : l));
        this.snackBar.open(`Noticia agregada a "${list.name}"`, 'Cerrar', { duration: 3000 });
      });
  }

  // Crea una alerta con el texto de la última búsqueda
  createAlert(): void {
    const keyword = this.lastQuery;
    if (!keyword) {
      return;
    }

    const alreadyExists = this.alerts.some(
      a => (a.keyword ?? '').toLowerCase() === keyword.toLowerCase()
    );
    if (alreadyExists) {
      this.showAlertMessage(`Ya tenés una alerta para "${keyword}"`);
      return;
    }

    this.creatingAlert = true;
    this.alertService
      .create(keyword)
      .pipe(
        switchMap(() => this.alertService.getNotifications()),
        finalize(() => (this.creatingAlert = false))
      )
      .subscribe(alerts => {
        this.alerts = alerts;
        this.showAlertMessage(`Alerta creada para "${keyword}"`);
      });
  }

  private showAlertMessage(message: string): void {
    this.snackBar
      .open(message, 'Ver alertas', { duration: 5000 })
      .onAction()
      .subscribe(() => this.router.navigate(['/alerts']));
  }

  // Quita la marca "[+1234 chars]" de NewsAPI, restos de HTML y espacios de más
  private cleanText(text?: string): string {
    return (text ?? '')
      .replace(/\s*\[\+\d+\s*chars\]\s*$/i, '')
      .replace(/<[^>]*>/g, '')
      .replace(/\s+/g, ' ')
      .trim();
  }
}