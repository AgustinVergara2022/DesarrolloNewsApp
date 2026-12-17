using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Volo.Abp.Domain.Entities;

namespace NewsApp.Alerts
{
    public class AlertNotification : Entity<int>
    {
        public int AlertId { get; set; }
        public string Title { get; set; }
        public string Url { get; set; }
        public DateTime? PublishedAt { get; set; }
    }
}
