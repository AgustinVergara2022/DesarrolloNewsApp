import { Component, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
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
  listName = '';
  news: NewsDto[] = [];
  loading = false;

  constructor(
    private route: ActivatedRoute,
    private readingListService: ReadingListService
  ) {}

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!id) {
      return;
    }

    this.loading = true;
    forkJoin({
      lists: this.readingListService.getList(),
      news: this.readingListService.getNews(id),
    })
      .pipe(finalize(() => (this.loading = false)))
      .subscribe(({ lists, news }) => {
        this.listName = lists.find(l => l.id === id)?.name ?? `Lista ${id}`;
        this.news = news;
      });
  }
}