import type { ApiStatsDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class StatsService {
  apiName = 'Default';
  

  getStats = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ApiStatsDto>({
      method: 'GET',
      url: '/api/app/stats/stats',
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
