import type { NewsDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class NewsService {
  apiName = 'Default';
  

  search = (query: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, NewsDto[]>({
      method: 'POST',
      url: '/api/app/news/search',
      params: { query },
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
