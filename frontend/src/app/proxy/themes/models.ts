import type { EntityDto } from '@abp/ng.core';

export interface ThemeDto extends EntityDto<number> {
  name?: string;
}
