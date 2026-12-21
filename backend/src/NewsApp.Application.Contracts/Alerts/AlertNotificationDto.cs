using System;
using System.Collections.Generic;
using System.Text;

namespace NewsApp.Alerts
{
    public class AlertNotificationDto
    {
        public int Id { get; set; }
        public string Keyword { get; set; }
        public string UserEmail { get; set; }
        public DateTime? LastSeenPublishedAt { get; set; }
    }
}
