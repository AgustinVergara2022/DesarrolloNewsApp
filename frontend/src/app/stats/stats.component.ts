import { Component, OnInit } from '@angular/core';
import { finalize } from 'rxjs/operators';
import { StatsService } from '../proxy/stats/stats.service';
import { ApiStatsDto } from '../proxy/stats/models';

@Component({
  selector: 'app-stats',
  templateUrl: './stats.component.html',
  styleUrls: ['./stats.component.scss'],
})
export class StatsComponent implements OnInit {
  stats: ApiStatsDto | null = null;
  loading = false;

  constructor(private statsService: StatsService) {}

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    this.loading = true;
    this.statsService
      .getStats()
      .pipe(finalize(() => (this.loading = false)))
      .subscribe(result => (this.stats = result));
  }
}