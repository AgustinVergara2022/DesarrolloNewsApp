using System;

namespace NewsApp.Alerts
{
    public class AlertNewsDto
    {
        public int Id { get; set; }
        public int AlertId { get; set; }
        public string Title { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public DateTime? PublishedAt { get; set; }
        public string Keyword { get; set; } = string.Empty;
    }
}