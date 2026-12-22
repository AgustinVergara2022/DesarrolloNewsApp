import type { CreateUpdateReadingListDto, ReadingListDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';
import type { NewsDto } from '../news/models';

@Injectable({
  providedIn: 'root',
})
export class ReadingListService {
  apiName = 'Default';
  

  addNews = (id: number, newsId: number, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ReadingListDto>({
      method: 'POST',
      url: `/api/app/reading-list/${id}/news/${newsId}`,
    },
    { apiName: this.apiName,...config });
  

  create = (input: CreateUpdateReadingListDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ReadingListDto>({
      method: 'POST',
      url: '/api/app/reading-list',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (id: number, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: `/api/app/reading-list/${id}`,
    },
    { apiName: this.apiName,...config });
  

  getList = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ReadingListDto[]>({
      method: 'GET',
      url: '/api/app/reading-list',
    },
    { apiName: this.apiName,...config });
  

  getNews = (id: number, config?: Partial<Rest.Config>) =>
    this.restService.request<any, NewsDto[]>({
      method: 'GET',
      url: `/api/app/reading-list/${id}/news`,
    },
    { apiName: this.apiName,...config });
  

  removeNews = (id: number, newsId: number, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ReadingListDto>({
      method: 'DELETE',
      url: `/api/app/reading-list/${id}/news/${newsId}`,
    },
    { apiName: this.apiName,...config });
  

  update = (id: number, input: CreateUpdateReadingListDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ReadingListDto>({
      method: 'PUT',
      url: `/api/app/reading-list/${id}`,
      body: input,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
