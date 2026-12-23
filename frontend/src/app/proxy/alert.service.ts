import type { AlertNewsDto, AlertNotificationDto } from './alerts/models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class AlertService {
  apiName = 'Default';
  

  create = (keyword: string, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'POST',
      url: '/api/app/alert',
      params: { keyword },
    },
    { apiName: this.apiName,...config });
  

  delete = (id: number, config?: Partial<Rest.Config>) =>
    this.restService.request<any, void>({
      method: 'DELETE',
      url: `/api/app/alert/${id}`,
    },
    { apiName: this.apiName,...config });
  

  getNews = (id: number, config?: Partial<Rest.Config>) =>
    this.restService.request<any, AlertNewsDto[]>({
      method: 'GET',
      url: `/api/app/alert/${id}/news`,
    },
    { apiName: this.apiName,...config });
  

  getNotifications = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, AlertNotificationDto[]>({
      method: 'GET',
      url: '/api/app/alert/notifications',
    },
    { apiName: this.apiName,...config });
  

  getUserNotifications = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, AlertNewsDto[]>({
      method: 'GET',
      url: '/api/app/alert/user-notifications',
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
