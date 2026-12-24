using System.Collections.Generic;
using System.Threading.Tasks;
using NewsApp.ReadingLists;
using NSubstitute;
using Shouldly;
using Volo.Abp.Authorization;
using Xunit;

namespace NewsApp.Controllers;

// Pruebas unitarias puras: el servicio de aplicación es un doble de prueba (NSubstitute),
// así que se verifica solo lo que hace el controlador: delegar cada acción en el servicio.
public class ReadingListsControllerTests
{
    private readonly IReadingListAppService _service = Substitute.For<IReadingListAppService>();
    private readonly ReadingListsController _controller;

    public ReadingListsControllerTests()
    {
        _controller = new ReadingListsController(_service);
    }

    [Fact]
    public async Task CreateAsync_Delega_En_El_Servicio_Y_Devuelve_Su_Resultado()
    {
        var input = new CreateUpdateReadingListDto { Name = "Para leer", NewsIds = new List<int> { 1, 2 } };
        var expected = new ReadingListDto { Id = 7, Name = "Para leer" };
        _service.CreateAsync(input).Returns(expected);

        var result = await _controller.CreateAsync(input);

        result.ShouldBeSameAs(expected);
        await _service.Received(1).CreateAsync(input);
    }

    [Fact]
    public async Task UpdateAsync_Delega_Con_El_Id_Y_El_Cuerpo()
    {
        var input = new CreateUpdateReadingListDto { Name = "Renombrada", NewsIds = new List<int>() };
        var expected = new ReadingListDto { Id = 5, Name = "Renombrada" };
        _service.UpdateAsync(5, input).Returns(expected);

        var result = await _controller.UpdateAsync(5, input);

        result.ShouldBeSameAs(expected);
        await _service.Received(1).UpdateAsync(5, input);
    }

    [Fact]
    public async Task DeleteAsync_Delega_Con_El_Id()
    {
        await _controller.DeleteAsync(5);

        await _service.Received(1).DeleteAsync(5);
    }

    [Fact]
    public async Task AddNewsAsync_Delega_Con_El_Id_De_La_Lista_Y_El_De_La_Noticia()
    {
        var expected = new ReadingListDto { Id = 5, Name = "Mi lista" };
        _service.AddNewsAsync(5, 9).Returns(expected);

        var result = await _controller.AddNewsAsync(5, 9);

        result.ShouldBeSameAs(expected);
        await _service.Received(1).AddNewsAsync(5, 9);
    }

    [Fact]
    public async Task Si_El_Servicio_Lanza_Una_Excepcion_El_Controlador_No_La_Oculta()
    {
        var input = new CreateUpdateReadingListDto { Name = "Ajena", NewsIds = new List<int>() };
        _service.UpdateAsync(5, input).Returns(
            Task.FromException<ReadingListDto>(new AbpAuthorizationException("No permitido")));

        await Should.ThrowAsync<AbpAuthorizationException>(
            () => _controller.UpdateAsync(5, input));
    }
}
