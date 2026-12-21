import { Component } from '@angular/core';
import { FormControl, Validators } from '@angular/forms';
import { finalize } from 'rxjs/operators';
import { NewsExternalService } from '../proxy/news/news-external.service';
import { NewsDto } from '../proxy/news/models';

@Component({
  selector: 'app-news-search',
  templateUrl: './news-search.component.html',
  styleUrls: ['./news-search.component.scss'],
})
export class NewsSearchComponent {
  query = new FormControl('', { nonNullable: true, validators: [Validators.required] });
  pageSize = 20;

  news: NewsDto[] = [];
  loading = false;
  searched = false;

  constructor(private newsExternalService: NewsExternalService) {}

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
}