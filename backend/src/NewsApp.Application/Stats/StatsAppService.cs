using System;
using System.Linq;
using System.Threading.Tasks;
using NewsApp.Alerts;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

namespace NewsApp.Stats
{
    public class StatsAppService : ApplicationService
    {
        private readonly IRepository<Alert, int> _alertRepo;
        private readonly IRepository<AlertNotification, int> _notificationRepo;
        private readonly IRepository<ApiAccessLog, int> _accessLogRepo;

        public StatsAppService(
            IRepository<Alert, int> alertRepo,
            IRepository<AlertNotification, int> notificationRepo,
            IRepository<ApiAccessLog, int> accessLogRepo)
        {
            _alertRepo = alertRepo;
            _notificationRepo = notificationRepo;
            _accessLogRepo = accessLogRepo;
        }

        public async Task<ApiStatsDto> GetStatsAsync()
        {
            var todayStart = DateTime.UtcNow.Date;
            var weekStart = todayStart.AddDays(-6);

            var alertsCount = await _alertRepo.GetCountAsync();
            var notificationsCount = await _notificationRepo.GetCountAsync();

            var logs = await _accessLogRepo.GetQueryableAsync();
            var totalRequests = await AsyncExecuter.CountAsync(logs);
            var requestsToday = await AsyncExecuter.CountAsync(logs.Where(l => l.RequestedAt >= todayStart));
            var requestsLast7Days = await AsyncExecuter.CountAsync(logs.Where(l => l.RequestedAt >= weekStart));
            var rateLimited = await AsyncExecuter.CountAsync(logs.Where(l => l.StatusCode == 429));
            var failed = await AsyncExecuter.CountAsync(
                logs.Where(l => l.StatusCode != 429 && (l.StatusCode < 200 || l.StatusCode > 299)));

            return new ApiStatsDto
            {
                TotalAlerts = (int)alertsCount,
                TotalNotifications = (int)notificationsCount,
                TotalRequests = totalRequests,
                RequestsToday = requestsToday,
                RequestsLast7Days = requestsLast7Days,
                RateLimitedRequests = rateLimited,
                FailedRequests = failed
            };
        }
    }
}