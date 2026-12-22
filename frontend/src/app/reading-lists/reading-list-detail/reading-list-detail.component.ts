import { Component, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { forkJoin } from 'rxjs';
import { finalize } from 'rxjs/operators';
import { ReadingListService } from '../../proxy/reading-lists/reading-list.service';
import { NewsDto } from '../../proxy/news/models';

@Component({
  selector: 'app-reading-list-detail',
  templateUrl: './reading-list-detail.component.html',
  styleUrls: ['./reading-list-detail.component.scss'],
})
export class ReadingListDetailComponent implements OnInit {
  listId = 0;
  listName = '';
  news: NewsDto[] = [];
  loading = false;
  removing = false;

  constructor(
    private route: ActivatedRoute,
    private readingListService: ReadingListService,
    private snackBar: MatSnackBar
  ) {}

  ngOnInit(): void {
    this.listId = Number(this.route.snapshot.paramMap.get('id'));
    if (!this.listId) {
      return;
    }

    this.loading = true;
    forkJoin({
      lists: this.readingListService.getList(),
      news: this.readingListService.getNews(this.listId),
    })
      .pipe(finalize(() => (this.loading = false)))
      .subscribe(({ lists, news }) => {
        this.listName = lists.find(l => l.id === this.listId)?.name ?? `Lista ${this.listId}`;
        this.news = news;
      });
  }

  remove(item: NewsDto): void {
    if (!confirm(`¿Quitar "${item.title}" de esta lista?`)) {
      return;
    }

    this.removing = true;
    this.readingListService
      .removeNews(this.listId, item.id)
      .pipe(finalize(() => (this.removing = false)))
      .subscribe(() => {
        this.news = this.news.filter(n => n.id !== item.id);
        this.snackBar.open('Noticia quitada de la lista', 'Cerrar', { duration: 3000 });
      });
  }
}