using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Shouldly;
using Volo.Abp;
using Volo.Abp.Authorization;
using Volo.Abp.Domain.Repositories;
using Xunit;
using NewsEntity = NewsApp.News.News;

namespace NewsApp.ReadingLists;

public class ReadingListAppServiceTests : NewsAppApplicationTestBase
{
    private readonly IReadingListAppService _service;

    public ReadingListAppServiceTests()
    {
        _service = GetRequiredService<IReadingListAppService>();
    }

    // ---------------------------------------------------------------
    // GetListAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetListAsync_Devuelve_Solo_Las_Listas_Del_Usuario_Actual()
    {
        await InsertListAsync(UserA, "Lista A1");
        await InsertListAsync(UserA, "Lista A2");
        await InsertListAsync(UserB, "Lista B1");

        var result = await RunAsAsync(UserA, () => _service.GetListAsync());

        result.Select(l => l.Name).ShouldBe(new[] { "Lista A1", "Lista A2" });
        result.ShouldAllBe(l => l.OwnerUserId == UserA);
    }

    [Fact]
    public async Task GetListAsync_Sin_Sesion_Lanza_Excepcion()
    {
        await Should.ThrowAsync<AbpAuthorizationException>(
            () => RunAnonymousAsync(() => _service.GetListAsync()));
    }

    // ---------------------------------------------------------------
    // GetNewsAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task GetNewsAsync_Devuelve_Las_Noticias_En_El_Orden_De_La_Lista()
    {
        var n1 = await InsertNewsAsync("Noticia 1");
        await InsertNewsAsync("Noticia 2"); // no pertenece a la lista
        var n3 = await InsertNewsAsync("Noticia 3");
        var listId = await InsertListAsync(UserA, "Mi lista", n3, n1);

        var result = await RunAsAsync(UserA, () => _service.GetNewsAsync(listId));

        result.Select(n => n.Title).ShouldBe(new[] { "Noticia 3", "Noticia 1" });
    }

    [Fact]
    public async Task GetNewsAsync_Otro_Usuario_Lanza_Excepcion()
    {
        var listId = await InsertListAsync(UserA, "Lista privada");

        await Should.ThrowAsync<AbpAuthorizationException>(
            () => RunAsAsync(UserB, () => _service.GetNewsAsync(listId)));
    }

    [Fact]
    public async Task GetNewsAsync_Lista_Inexistente_Lanza_Excepcion()
    {
        await Should.ThrowAsync<UserFriendlyException>(
            () => RunAsAsync(UserA, () => _service.GetNewsAsync(9999)));
    }

    // ---------------------------------------------------------------
    // CreateAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task CreateAsync_Crea_La_Lista_Con_Sus_Noticias_En_Orden()
    {
        var n1 = await InsertNewsAsync("Noticia 1");
        var n2 = await InsertNewsAsync("Noticia 2");

        var result = await RunAsAsync(UserA, () => _service.CreateAsync(new CreateUpdateReadingListDto
        {
            Name = "Para leer",
            NewsIds = new List<int> { n2, n1 }
        }));

        result.Id.ShouldBeGreaterThan(0);
        result.Name.ShouldBe("Para leer");
        result.OwnerUserId.ShouldBe(UserA);
        result.NewsIds.ShouldBe(new[] { n2, n1 });

        // Quedó guardada: la ve su dueño
        var lists = await RunAsAsync(UserA, () => _service.GetListAsync());
        lists.ShouldHaveSingleItem().Id.ShouldBe(result.Id);
    }

    [Fact]
    public async Task CreateAsync_Sin_Noticias_Crea_Una_Lista_Vacia()
    {
        var result = await RunAsAsync(UserA, () => _service.CreateAsync(new CreateUpdateReadingListDto
        {
            Name = "Lista vacia",
            NewsIds = new List<int>()
        }));

        result.Name.ShouldBe("Lista vacia");
        result.NewsIds.ShouldBeEmpty();
    }

    // ---------------------------------------------------------------
    // UpdateAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task UpdateAsync_El_Dueno_Actualiza_El_Nombre_Y_Las_Noticias()
    {
        var n1 = await InsertNewsAsync("Noticia 1");
        var n2 = await InsertNewsAsync("Noticia 2");
        var listId = await InsertListAsync(UserA, "Original", n1);

        var result = await RunAsAsync(UserA, () => _service.UpdateAsync(listId, new CreateUpdateReadingListDto
        {
            Name = "Renombrada",
            NewsIds = new List<int> { n2 }
        }));

        result.Name.ShouldBe("Renombrada");
        result.NewsIds.ShouldBe(new[] { n2 });

        // El cambio quedó guardado
        var lists = await RunAsAsync(UserA, () => _service.GetListAsync());
        var saved = lists.ShouldHaveSingleItem();
        saved.Name.ShouldBe("Renombrada");
        saved.NewsIds.ShouldBe(new[] { n2 });
    }

    [Fact]
    public async Task UpdateAsync_Otro_Usuario_Lanza_Excepcion_Y_No_Modifica_La_Lista()
    {
        var listId = await InsertListAsync(UserA, "Original");

        await Should.ThrowAsync<AbpAuthorizationException>(
            () => RunAsAsync(UserB, () => _service.UpdateAsync(listId, new CreateUpdateReadingListDto
            {
                Name = "Intento ajeno",
                NewsIds = new List<int>()
            })));

        var lists = await RunAsAsync(UserA, () => _service.GetListAsync());
        lists.ShouldHaveSingleItem().Name.ShouldBe("Original");
    }

    [Fact]
    public async Task UpdateAsync_Lista_Inexistente_Lanza_Excepcion()
    {
        await Should.ThrowAsync<UserFriendlyException>(
            () => RunAsAsync(UserA, () => _service.UpdateAsync(9999, new CreateUpdateReadingListDto
            {
                Name = "No existe",
                NewsIds = new List<int>()
            })));
    }

    // ---------------------------------------------------------------
    // DeleteAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task DeleteAsync_El_Dueno_Elimina_La_Lista()
    {
        var n1 = await InsertNewsAsync("Noticia 1");
        var listId = await InsertListAsync(UserA, "A borrar", n1);

        await RunAsAsync(UserA, () => _service.DeleteAsync(listId));

        var lists = await RunAsAsync(UserA, () => _service.GetListAsync());
        lists.ShouldBeEmpty();
    }

    [Fact]
    public async Task DeleteAsync_Otro_Usuario_Lanza_Excepcion_Y_No_Elimina_La_Lista()
    {
        var listId = await InsertListAsync(UserA, "Protegida");

        await Should.ThrowAsync<AbpAuthorizationException>(
            () => RunAsAsync(UserB, () => _service.DeleteAsync(listId)));

        var lists = await RunAsAsync(UserA, () => _service.GetListAsync());
        lists.ShouldHaveSingleItem();
    }

    [Fact]
    public async Task DeleteAsync_Lista_Inexistente_Lanza_Excepcion()
    {
        await Should.ThrowAsync<UserFriendlyException>(
            () => RunAsAsync(UserA, () => _service.DeleteAsync(9999)));
    }

    // ---------------------------------------------------------------
    // AddNewsAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task AddNewsAsync_Agrega_La_Noticia_Al_Final_De_La_Lista()
    {
        var n1 = await InsertNewsAsync("Noticia 1");
        var n2 = await InsertNewsAsync("Noticia 2");
        var listId = await InsertListAsync(UserA, "Mi lista", n1);

        var result = await RunAsAsync(UserA, () => _service.AddNewsAsync(listId, n2));

        result.NewsIds.ShouldBe(new[] { n1, n2 });
    }

    [Fact]
    public async Task AddNewsAsync_No_Duplica_Una_Noticia_Que_Ya_Esta_En_La_Lista()
    {
        var n1 = await InsertNewsAsync("Noticia 1");
        var listId = await InsertListAsync(UserA, "Mi lista", n1);

        var result = await RunAsAsync(UserA, () => _service.AddNewsAsync(listId, n1));

        result.NewsIds.ShouldBe(new[] { n1 });
    }

    [Fact]
    public async Task AddNewsAsync_Noticia_Inexistente_Lanza_Excepcion()
    {
        var listId = await InsertListAsync(UserA, "Mi lista");

        await Should.ThrowAsync<UserFriendlyException>(
            () => RunAsAsync(UserA, () => _service.AddNewsAsync(listId, 9999)));
    }

    [Fact]
    public async Task AddNewsAsync_Otro_Usuario_Lanza_Excepcion()
    {
        var n1 = await InsertNewsAsync("Noticia 1");
        var listId = await InsertListAsync(UserA, "Mi lista");

        await Should.ThrowAsync<AbpAuthorizationException>(
            () => RunAsAsync(UserB, () => _service.AddNewsAsync(listId, n1)));
    }

    [Fact]
    public async Task AddNewsAsync_Sin_Sesion_Lanza_Excepcion()
    {
        var n1 = await InsertNewsAsync("Noticia 1");
        var listId = await InsertListAsync(UserA, "Mi lista");

        await Should.ThrowAsync<AbpAuthorizationException>(
            () => RunAnonymousAsync(() => _service.AddNewsAsync(listId, n1)));
    }

    // ---------------------------------------------------------------
    // RemoveNewsAsync
    // ---------------------------------------------------------------

    [Fact]
    public async Task RemoveNewsAsync_Quita_La_Noticia_De_La_Lista()
    {
        var n1 = await InsertNewsAsync("Noticia 1");
        var n2 = await InsertNewsAsync("Noticia 2");
        var listId = await InsertListAsync(UserA, "Mi lista", n1, n2);

        var result = await RunAsAsync(UserA, () => _service.RemoveNewsAsync(listId, n1));

        result.NewsIds.ShouldBe(new[] { n2 });

        // El cambio quedó guardado
        var news = await RunAsAsync(UserA, () => _service.GetNewsAsync(listId));
        news.Select(n => n.Title).ShouldBe(new[] { "Noticia 2" });
    }

    [Fact]
    public async Task RemoveNewsAsync_Si_La_Noticia_No_Esta_La_Lista_No_Cambia()
    {
        var n1 = await InsertNewsAsync("Noticia 1");
        var n2 = await InsertNewsAsync("Noticia 2");
        var listId = await InsertListAsync(UserA, "Mi lista", n1);

        var result = await RunAsAsync(UserA, () => _service.RemoveNewsAsync(listId, n2));

        result.NewsIds.ShouldBe(new[] { n1 });
    }

    [Fact]
    public async Task RemoveNewsAsync_Otro_Usuario_Lanza_Excepcion()
    {
        var n1 = await InsertNewsAsync("Noticia 1");
        var listId = await InsertListAsync(UserA, "Mi lista", n1);

        await Should.ThrowAsync<AbpAuthorizationException>(
            () => RunAsAsync(UserB, () => _service.RemoveNewsAsync(listId, n1)));

        var news = await RunAsAsync(UserA, () => _service.GetNewsAsync(listId));
        news.ShouldHaveSingleItem();
    }

    // ---------------------------------------------------------------
    // Datos de prueba (se insertan directo en la base, sin pasar por el servicio)
    // ---------------------------------------------------------------

    private async Task<int> InsertNewsAsync(string title)
    {
        return await WithUnitOfWorkAsync(async () =>
        {
            var repository = GetRequiredService<IRepository<NewsEntity, int>>();
            var news = await repository.InsertAsync(
                new NewsEntity { Title = title, Content = "Contenido de " + title },
                autoSave: true);
            return news.Id;
        });
    }

    private async Task<int> InsertListAsync(Guid ownerId, string name, params int[] newsIds)
    {
        return await WithUnitOfWorkAsync(async () =>
        {
            var repository = GetRequiredService<IRepository<ReadingList, int>>();

            var list = new ReadingList { Name = name, OwnerUserId = ownerId };
            var order = 0;
            foreach (var newsId in newsIds)
            {
                list.Items.Add(new ReadingListItem { NewsId = newsId, Order = order++ });
            }

            var saved = await repository.InsertAsync(list, autoSave: true);
            return saved.Id;
        });
    }
}
