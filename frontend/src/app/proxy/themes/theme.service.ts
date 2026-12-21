import type { ThemeDto } from './models';
import { RestService, Rest } from '@abp/ng.core';
import { Injectable } from '@angular/core';

@Injectable({
  providedIn: 'root',
})
export class ThemeService {
  apiName = 'Default';
  

  getThemes = (id: number, config?: Partial<Rest.Config>) =>
    this.restService.request<any, ThemeDto>({
      method: 'GET',
      url: `/api/app/theme/${id}/themes`,
    },
    { apiName: this.apiName,...config });
  

  getThemes = (config?: Partial<Rest.Config>) =>
    this.restService.request<any, ThemeDto[]>({
      method: 'GET',
      url: '/api/app/theme/themes',
    },
    { apiName: this.apiName,...config });

  constructor(private restService: RestService) {}
}
