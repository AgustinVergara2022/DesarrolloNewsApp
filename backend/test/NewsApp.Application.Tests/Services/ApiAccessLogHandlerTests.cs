using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using NewsApp.Stats;
using Volo.Abp.Domain.Repositories;
using Xunit;

namespace NewsApp.EntityFrameworkCore.Services;

// Verifica que cada consulta a NewsAPI queda registrada en la tabla ApiAccessLogs.
// La respuesta de NewsAPI es falsa; la base de datos es SQLite en memoria.
public class ApiAccessLogHandlerTests : NewsAppApplicationTestBase
{
    [Fact]
    public async Task Registra_La_Consulta_Exitosa()
    {
        using var client = CreateClient(StubHttpMessageHandler.Json("{}"));

        var response = await client.GetAsync("everything?q=bitcoin&pageSize=5");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);

        var logs = await GetLogsAsync();
        var log = logs.ShouldHaveSingleItem();
        log.StatusCode.ShouldBe(200);
        log.Endpoint.ShouldBe("/v2/everything");
        log.Query.ShouldBe("bitcoin");
        log.RequestedAt.ShouldBeGreaterThan(DateTime.UtcNow.AddMinutes(-1));
    }

    [Fact]
    public async Task Registra_El_Rechazo_Por_Cupo_Y_Devuelve_La_Respuesta_Sin_Cambios()
    {
        using var client = CreateClient(StubHttpMessageHandler.Json("{}", HttpStatusCode.TooManyRequests));

        var response = await client.GetAsync("everything?q=boca%20juniors");

        response.StatusCode.ShouldBe(HttpStatusCode.TooManyRequests);

        var logs = await GetLogsAsync();
        var log = logs.ShouldHaveSingleItem();
        log.StatusCode.ShouldBe(429);
        log.Query.ShouldBe("boca juniors");
    }

    [Fact]
    public async Task Si_No_Hay_Respuesta_Registra_Cero_Y_Relanza_La_Excepcion()
    {
        using var client = CreateClient(StubHttpMessageHandler.Throwing(new HttpRequestException("sin conexion")));

        await Should.ThrowAsync<HttpRequestException>(
            () => client.GetAsync("everything?q=bitcoin"));

        var logs = await GetLogsAsync();
        logs.ShouldHaveSingleItem().StatusCode.ShouldBe(0);
    }

    [Fact]
    public async Task Trunca_El_Texto_Buscado_A_250_Caracteres()
    {
        using var client = CreateClient(StubHttpMessageHandler.Json("{}"));

        await client.GetAsync("everything?q=" + new string('a', 300));

        var logs = await GetLogsAsync();
        logs.ShouldHaveSingleItem().Query!.Length.ShouldBe(250);
    }

    [Fact]
    public async Task Si_Falla_El_Guardado_La_Consulta_A_NewsAPI_No_Se_Rompe()
    {
        // Una fábrica de ámbitos que siempre falla, para simular que la base no responde
        var brokenScopeFactory = Substitute.For<IServiceScopeFactory>();
        brokenScopeFactory.CreateScope().Returns(_ => throw new InvalidOperationException("sin base"));

        using var client = CreateClient(StubHttpMessageHandler.Json("{}"), brokenScopeFactory);

        var response = await client.GetAsync("everything?q=bitcoin");

        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private HttpClient CreateClient(StubHttpMessageHandler inner, IServiceScopeFactory? scopeFactory = null)
    {
        var handler = new ApiAccessLogHandler(
            scopeFactory ?? GetRequiredService<IServiceScopeFactory>(),
            NullLogger<ApiAccessLogHandler>.Instance)
        {
            InnerHandler = inner
        };

        return new HttpClient(handler)
        {
            BaseAddress = new Uri("https://newsapi.org/v2/")
        };
    }

    private Task<List<ApiAccessLog>> GetLogsAsync()
    {
        return WithUnitOfWorkAsync(async () =>
        {
            var repository = GetRequiredService<IRepository<ApiAccessLog, int>>();
            return await repository.GetListAsync();
        });
    }
}
