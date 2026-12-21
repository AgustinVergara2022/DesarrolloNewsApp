import { NgModule } from '@angular/core';
import { RouterModule, Routes } from '@angular/router';
import { ReadingListsComponent } from './reading-lists.component';

const routes: Routes = [{ path: '', component: ReadingListsComponent }];

@NgModule({
  imports: [RouterModule.forChild(routes)],
  exports: [RouterModule]
})
export class ReadingListsRoutingModule { }
