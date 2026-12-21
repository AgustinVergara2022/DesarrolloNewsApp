import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';
import type { CreateUpdateReadingListDto, ReadingListDto } from '../reading-lists/models';

@Injectable({
  providedIn: 'root',
})
export class ReadingListsService {
  apiName = 'Default';
  

  addNews = (id: number, newsId: number, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ReadingListDto>({
      method: 'POST',
      url: `/api/reading-lists/${id}/news/${newsId}`,
    },
    { apiName: this.apiName,...config });
  

  create = (input: CreateUpdateReadingListDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ReadingListDto>({
      method: 'POST',
      url: '/api/reading-lists',
      body: input,
    },
    { apiName: this.apiName,...config });
  

  delete = (id: number, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: `/api/reading-lists/${id}`,
    },
    { apiName: this.apiName,...config });
  

  update = (id: number, input: CreateUpdateReadingListDto, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ReadingListDto>({
      method: 'PUT',
      url: `/api/reading-lists/${id}`,
      body: input,
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
