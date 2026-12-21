import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';
import type { NewsDto } from '../news/models';

@Injectable({
  providedIn: 'root',
})
export class NewsService {
  apiName = 'Default';
  

  externalSearch = (q: string, pageSize: number = 20, config?: Partial<Rest.Config>) =>
    this.restService.request<any, NewsDto[]>({
      method: 'GET',
      url: '/api/news/external-search',
      params: { q, pageSize },
    },
    { apiName: this.apiName,...config });
  

  search = (q: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, NewsDto[]>({
      method: 'GET',
      url: '/api/news/search',
      params: { q },
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
