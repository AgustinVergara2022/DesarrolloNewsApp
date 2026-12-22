import { Component, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { forkJoin } from 'rxjs';
import { MatDialog } from '@angular/material/dialog';
import { filter, finalize, switchMap, tap } from 'rxjs/operators';
import { ConfirmDialogComponent } from '../../shared/confirm-dialog/confirm-dialog.component';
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
    private snackBar: MatSnackBar,
    private dialog: MatDialog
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
    this.dialog
      .open(ConfirmDialogComponent, {
        data: {
          title: 'Quitar noticia',
          message: `¿Quitar "${item.title}" de esta lista?`,
          confirmText: 'Quitar',
        },
      })
      .afterClosed()
      .pipe(
        filter(confirmed => !!confirmed),
        tap(() => (this.removing = true)),
        switchMap(() =>
          this.readingListService
            .removeNews(this.listId, item.id)
            .pipe(finalize(() => (this.removing = false)))
        )
      )
      .subscribe(() => {
        this.news = this.news.filter(n => n.id !== item.id);
        this.snackBar.open('Noticia quitada de la lista', 'Cerrar', { duration: 3000 });
      });
  }
}