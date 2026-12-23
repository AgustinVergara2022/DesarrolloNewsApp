using NewsApp.Alerts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Volo.Abp;
using Volo.Abp.Application.Services;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Microsoft.AspNetCore.Authorization;

[Authorize]
public class AlertAppService : ApplicationService
{
    private readonly IRepository<Alert, int> _alertRepository;
    private readonly IRepository<AlertNotification, int> _notificationRepository;

    public AlertAppService(
        IRepository<Alert, int> alertRepository,
        IRepository<AlertNotification, int> notificationRepository)
    {
        _alertRepository = alertRepository;
        _notificationRepository = notificationRepository;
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

    // Devuelve las alertas del usuario logueado (antes devolvía las de todos)
    public async Task<List<AlertNotificationDto>> GetNotificationsAsync()
    {
        if (CurrentUser.Id == null)
        {
            throw new AbpAuthorizationException("Authentication is required.");
        }

        var userId = CurrentUser.Id.Value;
        var alerts = await _alertRepository.GetListAsync(a => a.UserId == userId);

        return alerts.OrderBy(a => a.Id).Select(a => new AlertNotificationDto
        {
            Id = a.Id,
            Keyword = a.Keyword,
            LastSeenPublishedAt = a.LastSeenPublishedAt,
            UserEmail = a.UserEmail
        }).ToList();
    }

    // Noticias detectadas por el worker para una alerta
    public async Task<List<AlertNewsDto>> GetNewsAsync(int id)
    {
        await GetOwnedAlertAsync(id);

        var items = await _notificationRepository.GetListAsync(n => n.AlertId == id);

        return items
            .OrderByDescending(n => n.PublishedAt)
            .Select(n => new AlertNewsDto
            {
                Id = n.Id,
                AlertId = n.AlertId,
                Title = n.Title,
                Url = n.Url,
                PublishedAt = n.PublishedAt
            }).ToList();
    }

    // Notificaciones persistidas de todas las alertas del usuario (no consulta NewsAPI)
    public async Task<List<AlertNewsDto>> GetUserNotificationsAsync()
    {
        if (CurrentUser.Id == null)
        {
            throw new AbpAuthorizationException("Authentication is required.");
        }

        var userId = CurrentUser.Id.Value;
        var alerts = await _alertRepository.GetListAsync(a => a.UserId == userId);

        if (!alerts.Any())
        {
            return new List<AlertNewsDto>();
        }

        var alertIds = alerts.Select(a => a.Id).ToList();
        var keywords = alerts.ToDictionary(a => a.Id, a => a.Keyword ?? string.Empty);

        var items = await _notificationRepository.GetListAsync(n => alertIds.Contains(n.AlertId));

        return items
            .OrderByDescending(n => n.PublishedAt)
            .Select(n => new AlertNewsDto
            {
                Id = n.Id,
                AlertId = n.AlertId,
                Keyword = keywords[n.AlertId],
                Title = n.Title,
                Url = n.Url,
                PublishedAt = n.PublishedAt
            }).ToList();
    }

    // Borra la alerta y sus notificaciones (solo el dueño)
    public async Task DeleteAsync(int id)
    {
        var alert = await GetOwnedAlertAsync(id);

        var notifications = await _notificationRepository.GetListAsync(n => n.AlertId == id);
        if (notifications.Any())
        {
            await _notificationRepository.DeleteManyAsync(notifications);
        }

        await _alertRepository.DeleteAsync(alert, autoSave: true);
    }

    private async Task<Alert> GetOwnedAlertAsync(int id)
    {
        if (CurrentUser.Id == null)
        {
            throw new AbpAuthorizationException("Authentication is required.");
        }

        var alert = await _alertRepository.FindAsync(id);
        if (alert == null)
        {
            throw new UserFriendlyException($"Alert with id {id} not found.");
        }

        if (alert.UserId != CurrentUser.Id.Value)
        {
            throw new AbpAuthorizationException("You are not allowed to access this alert.");
        }

        return alert;
    }
}