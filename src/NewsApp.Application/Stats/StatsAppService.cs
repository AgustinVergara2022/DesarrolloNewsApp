using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using NewsApp.Alerts;
using System.Threading.Tasks;

namespace NewsApp.Stats
{
    public class StatsAppService : ApplicationService
    {
        private readonly IRepository<Alert, int> _alertRepo;
        private readonly IRepository<AlertNotification, int> _notificationRepo;

        public StatsAppService(
            IRepository<Alert, int> alertRepo,
            IRepository<AlertNotification, int> notificationRepo)
        {
            _alertRepo = alertRepo;
            _notificationRepo = notificationRepo;
        }

        public async Task<ApiStatsDto> GetStatsAsync()
        {
            var alertsCount = await _alertRepo.GetCountAsync();
            var notificationsCount = await _notificationRepo.GetCountAsync();

            return new ApiStatsDto
            {
                TotalAlerts = (int) alertsCount,
                TotalNotifications = (int)notificationsCount,
                TotalRequests = (int)notificationsCount
            };
        }
    }
}