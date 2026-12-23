using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace NewsApp.Alerts;

public class AlertAppServiceTests : NewsAppApplicationTestBase
{
    private readonly AlertAppService _service;

    public AlertAppServiceTests()
    {
        _service = GetRequiredService<AlertAppService>();
    }

    // ---------------------------------------------------------------
    // CreateAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task CreateAsync_Guarda_La_Alerta_Con_El_Usuario_Y_Su_Email()
    {
        await RunAsAsync(UserA, () => _service.CreateAsync("bitcoin"), email: "ana@ejemplo.com");

        var alerts = await RunAsAsync(UserA, () => _service.GetNotificationsAsync());

        var alert = alerts.ShouldHaveSingleItem();
        alert.Keyword.ShouldBe("bitcoin");
        alert.UserEmail.ShouldBe("ana@ejemplo.com");
        alert.LastSeenPublishedAt.ShouldBeNull(); // todavía no se detectó ninguna noticia
    }

    // ---------------------------------------------------------------
    // GetNotificationsAsync (devuelve las alertas del usuario)
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetNotificationsAsync_Devuelve_Solo_Las_Alertas_Del_Usuario_Actual()
    {
        await InsertAlertAsync(UserA, "bitcoin");
        await InsertAlertAsync(UserA, "ethereum");
        await InsertAlertAsync(UserB, "tesla");

        var result = await RunAsAsync(UserA, () => _service.GetNotificationsAsync());

        result.Select(a => a.Keyword).ShouldBe(new[] { "bitcoin", "ethereum" });
    }

    [Fact]
    public async Task GetNotificationsAsync_Sin_Sesion_Lanza_Excepcion()
    {
        await Should.ThrowAsync<AbpAuthorizationException>(
            () => RunAnonymousAsync(() => _service.GetNotificationsAsync()));
    }

    // ---------------------------------------------------------------
    // GetNewsAsync (noticias detectadas para una alerta)
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetNewsAsync_Devuelve_Las_Noticias_De_La_Alerta_La_Mas_Reciente_Primero()
    {
        var alertId = await InsertAlertAsync(UserA, "bitcoin");
        var otherAlertId = await InsertAlertAsync(UserA, "ethereum");
        await InsertNotificationAsync(alertId, "Vieja", new DateTime(2026, 12, 1));
        await InsertNotificationAsync(alertId, "Reciente", new DateTime(2026, 12, 20));
        await InsertNotificationAsync(alertId, "Media", new DateTime(2026, 12, 10));
        await InsertNotificationAsync(otherAlertId, "De otra alerta", new DateTime(2026, 12, 15));

        var result = await RunAsAsync(UserA, () => _service.GetNewsAsync(alertId));

        result.Select(n => n.Title).ShouldBe(new[] { "Reciente", "Media", "Vieja" });
        result.ShouldAllBe(n => n.AlertId == alertId);
        result[0].Url.ShouldBe("https://ejemplo.com/Reciente");
    }

    [Fact]
    public async Task GetNewsAsync_Otro_Usuario_Lanza_Excepcion()
    {
        var alertId = await InsertAlertAsync(UserA, "bitcoin");

        await Should.ThrowAsync<AbpAuthorizationException>(
            () => RunAsAsync(UserB, () => _service.GetNewsAsync(alertId)));
    }

    [Fact]
    public async Task GetNewsAsync_Alerta_Inexistente_Lanza_Excepcion()
    {
        await Should.ThrowAsync<UserFriendlyException>(
            () => RunAsAsync(UserA, () => _service.GetNewsAsync(9999)));
    }

    [Fact]
    public async Task GetNewsAsync_Sin_Sesion_Lanza_Excepcion()
    {
        var alertId = await InsertAlertAsync(UserA, "bitcoin");

        await Should.ThrowAsync<AbpAuthorizationException>(
            () => RunAnonymousAsync(() => _service.GetNewsAsync(alertId)));
    }

    // ---------------------------------------------------------------
    // GetUserNotificationsAsync (todas las noticias detectadas del usuario)
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetUserNotificationsAsync_Devuelve_Las_Noticias_De_Todas_Las_Alertas_Del_Usuario()
    {
        var bitcoinId = await InsertAlertAsync(UserA, "bitcoin");
        var ethereumId = await InsertAlertAsync(UserA, "ethereum");
        var teslaId = await InsertAlertAsync(UserB, "tesla");
        await InsertNotificationAsync(bitcoinId, "B1", new DateTime(2026, 12, 5));
        await InsertNotificationAsync(ethereumId, "E1", new DateTime(2026, 12, 15));
        await InsertNotificationAsync(teslaId, "T1", new DateTime(2026, 12, 20)); // es de otro usuario

        var result = await RunAsAsync(UserA, () => _service.GetUserNotificationsAsync());

        result.Select(n => n.Title).ShouldBe(new[] { "E1", "B1" });
        result.Select(n => n.Keyword).ShouldBe(new[] { "ethereum", "bitcoin" });
    }

    [Fact]
    public async Task GetUserNotificationsAsync_Usuario_Sin_Alertas_Devuelve_Lista_Vacia()
    {
        await InsertAlertAsync(UserB, "tesla");

        var result = await RunAsAsync(UserA, () => _service.GetUserNotificationsAsync());

        result.ShouldBeEmpty();
    }

    [Fact]
    public async Task GetUserNotificationsAsync_Sin_Sesion_Lanza_Excepcion()
    {
        await Should.ThrowAsync<AbpAuthorizationException>(
            () => RunAnonymousAsync(() => _service.GetUserNotificationsAsync()));
    }

    // ---------------------------------------------------------------
    // DeleteAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task DeleteAsync_El_Dueno_Elimina_La_Alerta_Y_Sus_Noticias()
    {
        var alertId = await InsertAlertAsync(UserA, "bitcoin");
        var otherUserAlertId = await InsertAlertAsync(UserB, "tesla");
        await InsertNotificationAsync(alertId, "N1", new DateTime(2026, 12, 1));
        await InsertNotificationAsync(alertId, "N2", new DateTime(2026, 12, 2));
        await InsertNotificationAsync(otherUserAlertId, "T1", new DateTime(2026, 12, 3));

        await RunAsAsync(UserA, () => _service.DeleteAsync(alertId));

        var alerts = await RunAsAsync(UserA, () => _service.GetNotificationsAsync());
        alerts.ShouldBeEmpty();

        // Solo sobrevive la noticia de la alerta del otro usuario
        var remaining = await CountNotificationsAsync();
        remaining.ShouldBe(1);
    }

    [Fact]
    public async Task DeleteAsync_Otro_Usuario_Lanza_Excepcion_Y_No_Elimina_La_Alerta()
    {
        var alertId = await InsertAlertAsync(UserA, "bitcoin");
        await InsertNotificationAsync(alertId, "N1", new DateTime(2026, 12, 1));

        await Should.ThrowAsync<AbpAuthorizationException>(
            () => RunAsAsync(UserB, () => _service.DeleteAsync(alertId)));

        var alerts = await RunAsAsync(UserA, () => _service.GetNotificationsAsync());
        alerts.ShouldHaveSingleItem();
        (await CountNotificationsAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task DeleteAsync_Alerta_Inexistente_Lanza_Excepcion()
    {
        await Should.ThrowAsync<UserFriendlyException>(
            () => RunAsAsync(UserA, () => _service.DeleteAsync(9999)));
    }

    [Fact]
    public async Task DeleteAsync_Sin_Sesion_Lanza_Excepcion()
    {
        var alertId = await InsertAlertAsync(UserA, "bitcoin");

        await Should.ThrowAsync<AbpAuthorizationException>(
            () => RunAnonymousAsync(() => _service.DeleteAsync(alertId)));
    }

    // ---------------------------------------------------------------
    // Datos de prueba (se insertan directo en la base, sin pasar por el servicio)
    // ---------------------------------------------------------------

    private async Task<int> InsertAlertAsync(Guid userId, string keyword)
    {
        return await WithUnitOfWorkAsync(async () =>
        {
            var repository = GetRequiredService<IRepository<Alert, int>>();
            var alert = await repository.InsertAsync(
                new Alert { UserId = userId, UserEmail = "usuario@ejemplo.com", Keyword = keyword },
                autoSave: true);
            return alert.Id;
        });
    }

    private async Task InsertNotificationAsync(int alertId, string title, DateTime publishedAt)
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var repository = GetRequiredService<IRepository<AlertNotification, int>>();
            await repository.InsertAsync(
                new AlertNotification
                {
                    AlertId = alertId,
                    Title = title,
                    Url = "https://ejemplo.com/" + title,
                    PublishedAt = publishedAt
                },
                autoSave: true);
        });
    }

    private async Task<long> CountNotificationsAsync()
    {
        return await WithUnitOfWorkAsync(async () =>
        {
            var repository = GetRequiredService<IRepository<AlertNotification, int>>();
            return await repository.GetCountAsync();
        });
    }
}
