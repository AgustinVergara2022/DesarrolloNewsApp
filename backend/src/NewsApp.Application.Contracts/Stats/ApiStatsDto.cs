namespace NewsApp.Stats
{
    public class ApiStatsDto
    {
        public int TotalRequests { get; set; }
        public int TotalAlerts { get; set; }
        public int TotalNotifications { get; set; }
        public int RequestsToday { get; set; }
        public int RequestsLast7Days { get; set; }
        public int RateLimitedRequests { get; set; }
        public int FailedRequests { get; set; }
    }
}