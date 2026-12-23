using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using NSubstitute;
using Shouldly;
using Xunit;

namespace NewsApp.EntityFrameworkCore.Services;

// Pruebas unitarias puras del cliente que usa el worker de alertas.
// No llaman a NewsAPI: StubHttpMessageHandler devuelve respuestas preparadas.
public class NewsApiClientTests
{
    private const string TwoArticlesJson = """
    {
      "status": "ok",
      "totalResults": 2,
      "articles": [
        {
          "source": { "id": null, "name": "Fuente 1" },
          "author": "Ana",
          "title": "Titulo 1",
          "description": "Descripcion 1",
          "url": "https://ejemplo.com/1",
          "urlToImage": null,
          "publishedAt": "2026-12-20T10:00:00Z",
          "content": "Contenido 1"
        },
        {
          "source": { "id": null, "name": "Fuente 2" },
          "author": null,
          "title": "Titulo 2",
          "description": null,
          "url": "https://ejemplo.com/2",
          "urlToImage": null,
          "publishedAt": "2026-12-21T08:30:00Z",
          "content": null
        }
      ]
    }
    """;

    [Fact]
    public async Task GetArticlesAsync_Convierte_Los_Articulos_En_NewsArticle()
    {
        var client = CreateClient(StubHttpMessageHandler.Json(TwoArticlesJson));

        var result = await client.GetArticlesAsync("bitcoin");

        result.Count.ShouldBe(2);

        result[0].Title.ShouldBe("Titulo 1");
        result[0].Url.ShouldBe("https://ejemplo.com/1");
        result[0].PublishedAt.ShouldBe(new DateTime(2026, 12, 20, 10, 0, 0, DateTimeKind.Utc));

        result[1].Title.ShouldBe("Titulo 2");
        result[1].Url.ShouldBe("https://ejemplo.com/2");
        result[1].PublishedAt.ShouldBe(new DateTime(2026, 12, 21, 8, 30, 0, DateTimeKind.Utc));
    }

    [Fact]
    public async Task GetArticlesAsync_Arma_La_Url_Con_El_Texto_Escapado_Y_Ordenado_Por_Fecha()
    {
        var handler = StubHttpMessageHandler.Json(TwoArticlesJson);
        var client = CreateClient(handler);

        await client.GetArticlesAsync("boca juniors");

        handler.CallCount.ShouldBe(1);
        var uri = handler.LastRequest!.RequestUri!;
        uri.AbsolutePath.ShouldBe("/v2/everything");
        uri.Query.ShouldContain("q=boca%20juniors");
        uri.Query.ShouldContain("sortBy=publishedAt");
    }

    [Fact]
    public async Task GetArticlesAsync_Sin_Articulos_Devuelve_Lista_Vacia()
    {
        var client = CreateClient(StubHttpMessageHandler.Json("""{ "status": "ok", "totalResults": 0 }"""));

        var result = await client.GetArticlesAsync("bitcoin");

        result.ShouldBeEmpty();
    }

    [Theory]
    [InlineData(HttpStatusCode.TooManyRequests, "429")]
    [InlineData(HttpStatusCode.InternalServerError, "500")]
    public async Task GetArticlesAsync_Si_NewsAPI_Responde_Con_Error_Lanza_HttpRequestException(
        HttpStatusCode status,
        string expectedCode)
    {
        var client = CreateClient(StubHttpMessageHandler.Json("{}", status));

        var exception = await Should.ThrowAsync<HttpRequestException>(
            () => client.GetArticlesAsync("bitcoin"));

        exception.Message.ShouldContain(expectedCode);
    }

    [Fact]
    public async Task GetArticlesAsync_Si_Falla_La_Conexion_Relanza_La_Excepcion()
    {
        var client = CreateClient(StubHttpMessageHandler.Throwing(new HttpRequestException("sin conexion")));

        await Should.ThrowAsync<HttpRequestException>(
            () => client.GetArticlesAsync("bitcoin"));
    }

    private static NewsApiClient CreateClient(StubHttpMessageHandler handler)
    {
        var http = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://newsapi.org/v2/")
        };

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("NewsApi").Returns(http);

        return new NewsApiClient(factory);
    }
}
