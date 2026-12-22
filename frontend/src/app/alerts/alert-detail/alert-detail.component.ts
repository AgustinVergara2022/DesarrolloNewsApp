import { Component, OnInit } from '@angular/core';
import { ActivatedRoute } from '@angular/router';
import { forkJoin } from 'rxjs';
import { finalize } from 'rxjs/operators';
import { AlertService } from '../../proxy/alert.service';
import { AlertNewsDto } from '../../proxy/alerts/models';

@Component({
  selector: 'app-alert-detail',
  templateUrl: './alert-detail.component.html',
  styleUrls: ['./alert-detail.component.scss'],
})
export class AlertDetailComponent implements OnInit {
  keyword = '';
  news: AlertNewsDto[] = [];
  loading = false;

  constructor(private route: ActivatedRoute, private alertService: AlertService) {}

  ngOnInit(): void {
    const id = Number(this.route.snapshot.paramMap.get('id'));
    if (!id) {
      return;
    }

    this.loading = true;
    forkJoin({
      alerts: this.alertService.getNotifications(),
      news: this.alertService.getNews(id),
    })
      .pipe(finalize(() => (this.loading = false)))
      .subscribe(({ alerts, news }) => {
        this.keyword = alerts.find(a => a.id === id)?.keyword ?? `Alerta ${id}`;
        this.news = news;
      });
  }
}