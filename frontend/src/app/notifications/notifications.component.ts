import { Component, OnInit } from '@angular/core';
import { finalize } from 'rxjs/operators';
import { AlertService } from '../proxy/alert.service';
import { AlertNewsDto } from '../proxy/alerts/models';

@Component({
  selector: 'app-notifications',
  templateUrl: './notifications.component.html',
  styleUrls: ['./notifications.component.scss'],
})
export class NotificationsComponent implements OnInit {
  items: AlertNewsDto[] = [];
  loading = false;

  constructor(private alertService: AlertService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.alertService
      .getUserNotifications()
      .pipe(finalize(() => (this.loading = false)))
      .subscribe(result => (this.items = result));
  }
}