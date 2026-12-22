import { Component, OnInit } from '@angular/core';
import { FormControl, Validators } from '@angular/forms';
import { MatSnackBar } from '@angular/material/snack-bar';
import { finalize } from 'rxjs/operators';
import { AlertService } from '../proxy/alert.service';
import { AlertNotificationDto } from '../proxy/alerts/models';

@Component({
  selector: 'app-alerts',
  templateUrl: './alerts.component.html',
  styleUrls: ['./alerts.component.scss'],
})
export class AlertsComponent implements OnInit {
  keyword = new FormControl('', { nonNullable: true, validators: [Validators.required] });

  items: AlertNotificationDto[] = [];
  displayedColumns = ['id', 'keyword', 'userEmail', 'lastSeenPublishedAt', 'actions'];

  loading = false;
  saving = false;

  constructor(private alertService: AlertService, private snackBar: MatSnackBar) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.alertService
      .getNotifications()
      .pipe(finalize(() => (this.loading = false)))
      .subscribe(result => (this.items = result));
  }

  create(): void {
    const text = this.keyword.value.trim();
    if (!text) {
      return;
    }

    this.saving = true;
    this.alertService
      .create(text)
      .pipe(finalize(() => (this.saving = false)))
      .subscribe(() => {
        this.keyword.reset('');
        this.snackBar.open(`Alerta creada para "${text}"`, 'Cerrar', { duration: 3000 });
        this.load();
      });
  }

  remove(item: AlertNotificationDto): void {
    if (!confirm(`¿Eliminar la alerta "${item.keyword}" y sus noticias detectadas?`)) {
      return;
    }

    this.alertService.delete(item.id).subscribe(() => {
      this.snackBar.open('Alerta eliminada', 'Cerrar', { duration: 3000 });
      this.load();
    });
  }
}