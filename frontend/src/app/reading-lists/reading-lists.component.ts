import { Component, OnInit } from '@angular/core';
import { FormControl, Validators } from '@angular/forms';
import { MatDialog } from '@angular/material/dialog';
import { filter, finalize, switchMap } from 'rxjs/operators';
import { ConfirmDialogComponent } from '../shared/confirm-dialog/confirm-dialog.component';
import { ReadingListService } from '../proxy/reading-lists/reading-list.service';
import { ReadingListDto } from '../proxy/reading-lists/models';

@Component({
  selector: 'app-reading-lists',
  templateUrl: './reading-lists.component.html',
  styleUrls: ['./reading-lists.component.scss'],
})
export class ReadingListsComponent implements OnInit {
  name = new FormControl('', { nonNullable: true, validators: [Validators.required] });

  lists: ReadingListDto[] = [];
  displayedColumns = ['id', 'name', 'newsCount', 'actions'];

  loading = false;
  saving = false;
  editing: ReadingListDto | null = null;

  constructor(private readingListService: ReadingListService, private dialog: MatDialog) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.readingListService
      .getList()
      .pipe(finalize(() => (this.loading = false)))
      .subscribe(result => (this.lists = result));
  }

  save(): void {
    const name = this.name.value.trim();
    if (!name) {
      return;
    }

    this.saving = true;

    const request$ = this.editing
      ? this.readingListService.update(this.editing.id, { name, newsIds: this.editing.newsIds })
      : this.readingListService.create({ name, newsIds: [] });

    request$.pipe(finalize(() => (this.saving = false))).subscribe(() => {
      this.cancelEdit();
      this.load();
    });
  }

  startEdit(list: ReadingListDto): void {
    this.editing = list;
    this.name.setValue(list.name ?? '');
  }

  cancelEdit(): void {
    this.editing = null;
    this.name.reset('');
  }

    remove(list: ReadingListDto): void {
    this.dialog
      .open(ConfirmDialogComponent, {
        data: { title: 'Eliminar lista', message: `¿Eliminar la lista "${list.name}"?` },
      })
      .afterClosed()
      .pipe(
        filter(confirmed => !!confirmed),
        switchMap(() => this.readingListService.delete(list.id))
      )
      .subscribe(() => this.load());
  }
}