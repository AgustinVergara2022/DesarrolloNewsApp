using Microsoft.EntityFrameworkCore;
using Volo.Abp.EntityFrameworkCore;
using NewsApp.Alerts;

namespace NewsApp.EntityFrameworkCore
{
    public partial class NewsAppDbContext : AbpDbContext<NewsAppDbContext>
    {
        public DbSet<AlertNotification> AlertNotifications { get; set; }

    }
}