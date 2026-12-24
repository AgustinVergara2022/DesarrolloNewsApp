using System;
using System.Linq;
using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using NewsApp.Controllers;
using NewsApp.News;
using NewsApp.ReadingLists;
using Shouldly;
using Xunit;

namespace NewsApp.Security;

// En las demás pruebas la autorización está desactivada (AddAlwaysAllowAuthorization),
// así que estas pruebas comprueban que los atributos [Authorize] realmente están puestos:
// son los que hacen que la API responda 401 a quien no inició sesión.
public class AuthorizationAttributesTests
{
    [Fact]
    public void ReadingListAppService_Exige_Sesion_Iniciada()
    {
        HasAuthorize(typeof(ReadingListAppService)).ShouldBeTrue();
    }

    [Fact]
    public void AlertAppService_Exige_Sesion_Iniciada()
    {
        HasAuthorize(typeof(AlertAppService)).ShouldBeTrue();
    }

    [Fact]
    public void ReadingListsController_Exige_Sesion_Iniciada()
    {
        HasAuthorize(typeof(ReadingListsController)).ShouldBeTrue();
    }

    [Fact]
    public void NewsAppService_SaveExternalAsync_Exige_Sesion_Iniciada()
    {
        var method = typeof(NewsAppService).GetMethod(nameof(NewsAppService.SaveExternalAsync));

        method.ShouldNotBeNull();
        method!.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).ShouldNotBeEmpty();
    }

    [Fact]
    public void NewsExternalAppService_La_Busqueda_Es_Publica()
    {
        // La búsqueda de noticias se puede usar sin iniciar sesión
        HasAuthorize(typeof(NewsExternalAppService)).ShouldBeFalse();
    }

    private static bool HasAuthorize(Type type)
    {
        return type.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true).Any();
    }
}
