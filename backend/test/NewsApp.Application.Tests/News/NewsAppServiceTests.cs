using System;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Xunit;
using NewsEntity = NewsApp.News.News;

namespace NewsApp.News;

public class NewsAppServiceTests : NewsAppApplicationTestBase
{
    private readonly INewsAppService _service;

    public NewsAppServiceTests()
    {
        _service = GetRequiredService<INewsAppService>();
    }

    // ---------------------------------------------------------------
    // SearchAsync (búsqueda en las noticias guardadas en la base)
    // ---------------------------------------------------------------

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SearchAsync_Con_Texto_Vacio_Devuelve_Lista_Vacia(string query)
    {
        await InsertSampleNewsAsync();

        var result = await WithUnitOfWorkAsync(() => _service.SearchAsync(query));

        result.ShouldBeEmpty();
    }

    [Fact]
    public async Task SearchAsync_Encuentra_Noticias_Por_El_Titulo()
    {
        await InsertSampleNewsAsync();

        var result = await WithUnitOfWorkAsync(() => _service.SearchAsync("Tesla"));

        var news = result.ShouldHaveSingleItem();
        news.Title.ShouldBe("Tesla presenta un modelo");
        news.Id.ShouldBeGreaterThan(0);
        news.Author.ShouldBe("Luis");
        news.PublishedAt.ShouldBe(new DateTime(2026, 12, 11, 9, 0, 0));
    }

    [Fact]
    public async Task SearchAsync_Encuentra_Noticias_Por_El_Contenido()
    {
        await InsertSampleNewsAsync();

        var result = await WithUnitOfWorkAsync(() => _service.SearchAsync("Lluvias"));

        result.ShouldHaveSingleItem().Title.ShouldBe("Clima en Buenos Aires");
    }

    [Fact]
    public async Task SearchAsync_Devuelve_Las_Coincidencias_Del_Titulo_Y_Del_Contenido()
    {
        await InsertSampleNewsAsync();

        var result = await WithUnitOfWorkAsync(() => _service.SearchAsync("Bitcoin"));

        result.Select(n => n.Title).ShouldBe(
            new[] { "Bitcoin alcanza un nuevo maximo", "Tesla presenta un modelo" },
            ignoreOrder: true);
    }

    [Fact]
    public async Task SearchAsync_Sin_Coincidencias_Devuelve_Lista_Vacia()
    {
        await InsertSampleNewsAsync();

        var result = await WithUnitOfWorkAsync(() => _service.SearchAsync("Inexistente"));

        result.ShouldBeEmpty();
    }

    // ---------------------------------------------------------------
    // SaveExternalAsync (guarda una noticia elegida desde la búsqueda externa)
    // ---------------------------------------------------------------

    [Fact]
    public async Task SaveExternalAsync_Guarda_La_Noticia_Y_Devuelve_Su_Id_Real()
    {
        var input = new NewsDto
        {
            Title = "Noticia externa",
            Content = "Contenido externo",
            Author = "Ana",
            PublishedAt = new DateTime(2026, 12, 20, 10, 0, 0),
            Url = "https://ejemplo.com/externa"
        };

        var result = await RunAsAsync(UserA, () => _service.SaveExternalAsync(input));

        result.Id.ShouldBeGreaterThan(0);
        result.Title.ShouldBe("Noticia externa");
        result.Content.ShouldBe("Contenido externo");
        result.Author.ShouldBe("Ana");
        result.PublishedAt.ShouldBe(new DateTime(2026, 12, 20, 10, 0, 0));
        result.Url.ShouldBeNull(); // la tabla de noticias todavía no guarda la URL

        // Quedó guardada: ahora la encuentra la búsqueda local
        var found = await WithUnitOfWorkAsync(() => _service.SearchAsync("Noticia externa"));
        found.ShouldHaveSingleItem().Id.ShouldBe(result.Id);
    }

    [Fact]
    public async Task SaveExternalAsync_Con_El_Mismo_Titulo_Y_Fecha_Reutiliza_La_Noticia()
    {
        var input = new NewsDto
        {
            Title = "Noticia repetida",
            Content = "Contenido",
            PublishedAt = new DateTime(2026, 12, 20, 10, 0, 0)
        };

        var first = await RunAsAsync(UserA, () => _service.SaveExternalAsync(input));
        var second = await RunAsAsync(UserB, () => _service.SaveExternalAsync(input));

        second.Id.ShouldBe(first.Id);
        (await CountNewsAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task SaveExternalAsync_Sin_Fecha_Tambien_Detecta_Duplicados()
    {
        var input = new NewsDto { Title = "Sin fecha", Content = "Contenido", PublishedAt = null };

        var first = await RunAsAsync(UserA, () => _service.SaveExternalAsync(input));
        var second = await RunAsAsync(UserA, () => _service.SaveExternalAsync(input));

        second.Id.ShouldBe(first.Id);
        (await CountNewsAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task SaveExternalAsync_Con_El_Mismo_Titulo_Y_Otra_Fecha_Guarda_Una_Noticia_Nueva()
    {
        var first = await RunAsAsync(UserA, () => _service.SaveExternalAsync(new NewsDto
        {
            Title = "Mismo titulo",
            Content = "Contenido",
            PublishedAt = new DateTime(2026, 12, 1)
        }));

        var second = await RunAsAsync(UserA, () => _service.SaveExternalAsync(new NewsDto
        {
            Title = "Mismo titulo",
            Content = "Contenido",
            PublishedAt = new DateTime(2026, 12, 2)
        }));

        second.Id.ShouldNotBe(first.Id);
        (await CountNewsAsync()).ShouldBe(2);
    }

    [Fact]
    public async Task SaveExternalAsync_Con_Contenido_Nulo_Lo_Guarda_Vacio()
    {
        var input = new NewsDto { Title = "Sin contenido", Content = null! };

        var result = await RunAsAsync(UserA, () => _service.SaveExternalAsync(input));

        result.Content.ShouldBe(string.Empty);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task SaveExternalAsync_Sin_Titulo_Lanza_Excepcion_Y_No_Guarda(string title)
    {
        var input = new NewsDto { Title = title, Content = "Contenido" };

        await Should.ThrowAsync<UserFriendlyException>(
            () => RunAsAsync(UserA, () => _service.SaveExternalAsync(input)));

        (await CountNewsAsync()).ShouldBe(0);
    }

    [Fact]
    public async Task SaveExternalAsync_Sin_Sesion_Lanza_Excepcion_Y_No_Guarda()
    {
        var input = new NewsDto { Title = "Noticia", Content = "Contenido" };

        await Should.ThrowAsync<AbpAuthorizationException>(
            () => RunAnonymousAsync(() => _service.SaveExternalAsync(input)));

        (await CountNewsAsync()).ShouldBe(0);
    }

    // ---------------------------------------------------------------
    // Datos de prueba (se insertan directo en la base)
    // ---------------------------------------------------------------

    private async Task InsertSampleNewsAsync()
    {
        await InsertNewsAsync(
            "Bitcoin alcanza un nuevo maximo", "El mercado reacciona", "Ana", new DateTime(2026, 12, 10, 8, 0, 0));
        await InsertNewsAsync(
            "Tesla presenta un modelo", "Analistas hablan de Bitcoin tambien", "Luis", new DateTime(2026, 12, 11, 9, 0, 0));
        await InsertNewsAsync(
            "Clima en Buenos Aires", "Lluvias durante el fin de semana", "Marta", new DateTime(2026, 12, 12, 7, 0, 0));
    }

    private async Task InsertNewsAsync(string title, string content, string author, DateTime publishedAt)
    {
        await WithUnitOfWorkAsync(async () =>
        {
            var repository = GetRequiredService<IRepository<NewsEntity, int>>();
            await repository.InsertAsync(
                new NewsEntity { Title = title, Content = content, Author = author, PublishedAt = publishedAt },
                autoSave: true);
        });
    }

    private async Task<long> CountNewsAsync()
    {
        return await WithUnitOfWorkAsync(async () =>
        {
            var repository = GetRequiredService<IRepository<NewsEntity, int>>();
            return await repository.GetCountAsync();
        });
    }
}
