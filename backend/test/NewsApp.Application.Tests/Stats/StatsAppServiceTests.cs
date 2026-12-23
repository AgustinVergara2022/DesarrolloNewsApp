using System;
using System.Threading.Tasks;
using NewsApp.Alerts;
using Shouldly;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace NewsApp.Stats;

public class StatsAppServiceTests : NewsAppApplicationTestBase
{
    private readonly StatsAppService _service;

    public StatsAppServiceTests()
    {
        _service = GetRequiredService<StatsAppService>();
    }

    [Fact]
    public async Task GetStatsAsync_Sin_Datos_Devuelve_Todo_En_Cero()
    {
        var result = await WithUnitOfWorkAsync(() => _service.GetStatsAsync());

        result.TotalRequests.ShouldBe(0);
        result.RequestsToday.ShouldBe(0);
        result.RequestsLast7Days.ShouldBe(0);
        result.RateLimitedRequests.ShouldBe(0);
        result.FailedRequests.ShouldBe(0);
        result.TotalAlerts.ShouldBe(0);
        result.TotalNotifications.ShouldBe(0);
    }

    [Fact]
    public async Task GetStatsAsync_Cuenta_Las_Alertas_Y_Notificaciones_De_Todos_Los_Usuarios()
    {
        var alertA = await InsertAlertAsync(UserA, "bitcoin");
        var alertB = await InsertAlertAsync(UserB, "tesla");
        await InsertNotificationAsync(alertA, "N1");
        await InsertNotificationAsync(alertA, "N2");
        await InsertNotificationAsync(alertB, "N3");

        var result = await WithUnitOfWorkAsync(() => _service.GetStatsAsync());

        result.TotalAlerts.ShouldBe(2);
        result.TotalNotifications.ShouldBe(3);
    }

    [Fact]
    public async Task GetStatsAsync_Clasifica_Las_Consultas_A_NewsAPI_Por_Fecha_Y_Estado()
    {
        var now = DateTime.UtcNow;

        // Cinco consultas de hoy: dos correctas, una rechazada por cupo y dos con error
        await InsertLogAsync(now, 200);
        await InsertLogAsync(now, 200);
        await InsertLogAsync(now, 429);
        await InsertLogAsync(now, 500);
        await InsertLogAsync(now, 0); // sin respuesta (falla de red)

        // Una de hace 3 días (dentro de la última semana) y una de hace 10 días (fuera)
        await InsertLogAsync(now.AddDays(-3), 200);
        await InsertLogAsync(now.AddDays(-10), 500);

        var result = await WithUnitOfWorkAsync(() => _service.GetStatsAsync());

        result.TotalRequests.ShouldBe(7);
        result.RequestsToday.ShouldBe(5);
        result.RequestsLast7Days.ShouldBe(6);
        result.RateLimitedRequests.ShouldBe(1);
        result.FailedRequests.ShouldBe(3); // 500 y 0 de hoy, más el 500 de hace 10 días
    }

    // ---------------------------------------------------------------
    // Datos de prueba (se insertan directo en la base)
    // ---------------------------------------------------------------

    private async Task InsertLogAsync(DateTime requestedAt, int statusCode)
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var repository = GetRequiredService<IRepository<ApiAccessLog, int>>();
            await repository.InsertAsync(
                new ApiAccessLog
                {
                    RequestedAt = requestedAt,
                    Endpoint = "/v2/everything",
                    Query = "bitcoin",
                    StatusCode = statusCode
                },
                autoSave: true);
        });
    }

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

    private async Task InsertNotificationAsync(int alertId, string title)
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
                    PublishedAt = DateTime.UtcNow
                },
                autoSave: true);
        });
    }
}
