using NewsApp.Alerts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;

public class AlertAppService : ApplicationService
{
    private readonly IRepository<Alert, int> _alertRepository;

    public AlertAppService(IRepository<Alert, int> alertRepository)
    {
        _alertRepository = alertRepository;
    }

    public async Task CreateAsync(string keyword)
    {
        var userId = CurrentUser.Id ?? Guid.Empty;
        var email = CurrentUser.Email;

        var alert = new Alert
        {
            UserId = userId,
            UserEmail = email,
            Keyword = keyword,
            LastSeenPublishedAt = null
        };

        await _alertRepository.InsertAsync(alert, autoSave: true);
    }

    public async Task<List<AlertNotificationDto>> GetNotificationsAsync()
    {
        var alerts = await _alertRepository.GetListAsync();

        return alerts.Select(a => new AlertNotificationDto
        {
            Id = a.Id,
            Keyword = a.Keyword,
            LastSeenPublishedAt = a.LastSeenPublishedAt,
            UserEmail = a.UserEmail
        }).ToList();
    }
}