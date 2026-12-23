using Microsoft.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using NewsApp.Alerts;
using NewsApp.Stats;

namespace NewsApp.EntityFrameworkCore
{
    public partial class NewsAppDbContext : AbpDbContext<NewsAppDbContext>
    {
        public DbSet<AlertNotification> AlertNotifications { get; set; }
        public DbSet<ApiAccessLog> ApiAccessLogs { get; set; }

    }
}