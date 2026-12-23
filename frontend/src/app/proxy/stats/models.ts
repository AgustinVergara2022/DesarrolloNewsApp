
export interface ApiStatsDto {
  totalRequests: number;
  totalAlerts: number;
  totalNotifications: number;
  requestsToday: number;
  requestsLast7Days: number;
  rateLimitedRequests: number;
  failedRequests: number;
}
