using System;
using System.Net;
using System.Net.Http;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace NewsApp.News;

// Pruebas unitarias puras: no usan base de datos ni internet.
// - StubHttpMessageHandler hace de NewsAPI (devuelve respuestas preparadas).
// - NSubstitute simula la fábrica de clientes HTTP (IHttpClientFactory).
public class NewsExternalAppServiceTests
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
          "content": "Contenido 1 [+120 chars]"
        },
        {
          "source": { "id": null, "name": "Fuente 2" },
          "author": null,
          "title": "Titulo 2",
          "description": "Descripcion 2",
          "url": "https://ejemplo.com/2",
          "urlToImage": null,
          "publishedAt": "2026-12-21T08:30:00Z",
          "content": null
        }
      ]
    }
    """;

    // ---------------------------------------------------------------
    // Texto de búsqueda vacío
    // ---------------------------------------------------------------

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SearchExternalAsync_Con_Texto_Vacio_Devuelve_Lista_Vacia_Y_No_Llama_A_La_Api(string query)
    {
        var handler = StubHttpMessageHandler.Json(TwoArticlesJson);
        var service = CreateService(handler);

        var result = await service.SearchExternalAsync(query);

        result.ShouldBeEmpty();
        handler.CallCount.ShouldBe(0);
    }

    // ---------------------------------------------------------------
    // Conversión de la respuesta
    // ---------------------------------------------------------------

    [Fact]
    public async Task SearchExternalAsync_Convierte_Los_Articulos_En_NewsDto()
    {
        var service = CreateService(StubHttpMessageHandler.Json(TwoArticlesJson));

        var result = await service.SearchExternalAsync("bitcoin");

        result.Count.ShouldBe(2);

        // Primer artículo: tiene contenido propio
        result[0].Id.ShouldBe(0); // las noticias externas todavía no se guardaron en la base
        result[0].Title.ShouldBe("Titulo 1");
        result[0].Content.ShouldBe("Contenido 1 [+120 chars]");
        result[0].Author.ShouldBe("Ana");
        result[0].Url.ShouldBe("https://ejemplo.com/1");
        result[0].PublishedAt.ShouldNotBeNull();
        result[0].PublishedAt!.Value.Year.ShouldBe(2026);

        // Segundo artículo: sin contenido, usa la descripción; sin autor
        result[1].Content.ShouldBe("Descripcion 2");
        result[1].Author.ShouldBeNull();
        result[1].Url.ShouldBe("https://ejemplo.com/2");
    }

    [Fact]
    public async Task SearchExternalAsync_Sin_Articulos_Devuelve_Lista_Vacia()
    {
        var service = CreateService(StubHttpMessageHandler.Json("""{ "status": "ok", "totalResults": 0 }"""));

        var result = await service.SearchExternalAsync("bitcoin");

        result.ShouldBeEmpty();
    }

    // ---------------------------------------------------------------
    // Armado de la URL
    // ---------------------------------------------------------------

    [Fact]
    public async Task SearchExternalAsync_Arma_La_Url_Con_El_Texto_Escapado_El_Tamano_Y_El_Idioma()
    {
        var handler = StubHttpMessageHandler.Json(TwoArticlesJson);
        var service = CreateService(handler);

        await service.SearchExternalAsync("boca juniors", pageSize: 15, language: "es");

        handler.CallCount.ShouldBe(1);
        handler.LastRequest!.RequestUri!.AbsoluteUri.ShouldBe(
            "https://newsapi.org/v2/everything?q=boca%20juniors&pageSize=15&language=es");
    }

    [Fact]
    public async Task SearchExternalAsync_Por_Defecto_Filtra_Por_Ingles()
    {
        var handler = StubHttpMessageHandler.Json(TwoArticlesJson);
        var service = CreateService(handler);

        await service.SearchExternalAsync("bitcoin");

        handler.LastRequest!.RequestUri!.Query.ShouldContain("language=en");
    }

    [Theory]
    [InlineData("en", true)]
    [InlineData("es", true)]
    [InlineData("all", false)] // "Todos": no se filtra por idioma
    [InlineData("fr", false)]  // idioma no permitido: se ignora
    [InlineData("", false)]
    public async Task SearchExternalAsync_Solo_Filtra_Por_Los_Idiomas_Permitidos(string language, bool shouldFilter)
    {
        var handler = StubHttpMessageHandler.Json(TwoArticlesJson);
        var service = CreateService(handler);

        await service.SearchExternalAsync("bitcoin", language: language);

        handler.LastRequest!.RequestUri!.Query.Contains("language=").ShouldBe(shouldFilter);
    }

    // ---------------------------------------------------------------
    // Errores de NewsAPI
    // ---------------------------------------------------------------

    [Fact]
    public async Task SearchExternalAsync_Si_NewsAPI_Responde_429_Informa_Que_Se_Agoto_El_Cupo()
    {
        var handler = StubHttpMessageHandler.Json(
            """{ "status": "error", "code": "rateLimited", "message": "Too many requests" }""",
            HttpStatusCode.TooManyRequests);
        var service = CreateService(handler);

        var exception = await Should.ThrowAsync<UserFriendlyException>(
            () => service.SearchExternalAsync("bitcoin"));

        exception.Message.ShouldContain("cupo");
    }

    [Fact]
    public async Task SearchExternalAsync_Si_NewsAPI_Responde_Otro_Error_Informa_Un_Mensaje_Generico()
    {
        var handler = StubHttpMessageHandler.Json("{}", HttpStatusCode.InternalServerError);
        var service = CreateService(handler);

        var exception = await Should.ThrowAsync<UserFriendlyException>(
            () => service.SearchExternalAsync("bitcoin"));

        exception.Message.ShouldNotContain("cupo");
    }

    [Fact]
    public async Task SearchExternalAsync_Si_Falla_La_Conexion_Relanza_La_Excepcion()
    {
        var handler = StubHttpMessageHandler.Throwing(new HttpRequestException("sin conexion"));
        var service = CreateService(handler);

        await Should.ThrowAsync<HttpRequestException>(
            () => service.SearchExternalAsync("bitcoin"));
    }

    // ---------------------------------------------------------------
    // Armado del servicio con sus dependencias falsas
    // ---------------------------------------------------------------

    private static NewsExternalAppService CreateService(StubHttpMessageHandler handler)
    {
        var client = new HttpClient(handler)
        {
            BaseAddress = new Uri("https://newsapi.org/v2/")
        };

        var factory = Substitute.For<IHttpClientFactory>();
        factory.CreateClient("NewsApi").Returns(client);

        return new NewsExternalAppService(factory, NullLogger<NewsExternalAppService>.Instance);
    }
}
