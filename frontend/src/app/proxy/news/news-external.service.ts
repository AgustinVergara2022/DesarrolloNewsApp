import type { NewsDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class NewsExternalService {
  apiName = 'Default';
  

  searchExternal = (query: string, pageSize: number = 20, language: string = "en", config?: Partial<Rest.Config>) =>
    this.restService.request<any, NewsDto[]>({
      method: 'POST',
      url: '/api/app/news-external/search-external',
      params: { query, pageSize, language },
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
