import { Component, OnInit } from '@angular/core';
import { FormControl, Validators } from '@angular/forms';
import { ConfigStateService } from '@abp/ng.core';
import { MatSnackBar } from '@angular/material/snack-bar';
import { finalize, switchMap } from 'rxjs/operators';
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
  pageSize = 20;

  news: NewsDto[] = [];
  lists: ReadingListDto[] = [];
  loading = false;
  searched = false;
  adding = false;

  constructor(
    private newsExternalService: NewsExternalService,
    private newsService: NewsService,
    private readingListService: ReadingListService,
    private config: ConfigStateService,
    private snackBar: MatSnackBar
  ) {}

  get isAuthenticated(): boolean {
    return !!this.config.getDeep('currentUser.isAuthenticated');
  }

  ngOnInit(): void {
    if (this.isAuthenticated) {
      this.readingListService.getList().subscribe(result => (this.lists = result));
    }
  }

  search(): void {
    const text = this.query.value.trim();
    if (!text) {
      return;
    }

    this.loading = true;
    this.newsExternalService
      .searchExternal(text, this.pageSize)
      .pipe(finalize(() => (this.loading = false)))
      .subscribe(result => {
        this.news = result;
        this.searched = true;
      });
  }

  addToList(item: NewsDto, list: ReadingListDto): void {
    this.adding = true;

    this.newsService
      .saveExternal(item)
      .pipe(
        switchMap(saved => this.readingListService.addNews(list.id, saved.id)),
        finalize(() => (this.adding = false))
      )
      .subscribe(() => {
        this.snackBar.open(`Noticia agregada a "${list.name}"`, 'Cerrar', { duration: 3000 });
      });
  }
}