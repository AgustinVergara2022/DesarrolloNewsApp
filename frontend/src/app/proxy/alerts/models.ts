
export interface AlertNewsDto {
  id: number;
  alertId: number;
  title?: string;
  url?: string;
  publishedAt?: string;
  keyword?: string;
}

export interface AlertNotificationDto {
  id: number;
  keyword?: string;
  userEmail?: string;
  lastSeenPublishedAt?: string;
}
