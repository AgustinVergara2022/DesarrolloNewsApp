using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using Volo.Abp.Security.Claims;

namespace NewsApp;

public abstract class NewsAppApplicationTestBase : NewsAppTestBase<NewsAppApplicationTestModule>
{
    // Usuarios simulados para las pruebas
    protected static readonly Guid UserA = Guid.Parse("11111111-1111-1111-1111-111111111111");
    protected static readonly Guid UserB = Guid.Parse("22222222-2222-2222-2222-222222222222");

    // Cambia el usuario actual hasta que se libere el objeto devuelto
    protected IDisposable LoginAs(Guid userId, string? email = null)
    {
        var claims = new List<Claim>
        {
            new Claim(AbpClaimTypes.UserId, userId.ToString()),
            new Claim(AbpClaimTypes.UserName, "usuario-" + userId.ToString("N").Substring(0, 4))
        };

        if (!string.IsNullOrEmpty(email))
        {
            claims.Add(new Claim(AbpClaimTypes.Email, email));
        }

        var accessor = GetRequiredService<ICurrentPrincipalAccessor>();
        return accessor.Change(new ClaimsPrincipal(new ClaimsIdentity(claims, "Test")));
    }

    // Simula una petición sin sesión iniciada
    protected IDisposable LoginAnonymous()
    {
        var accessor = GetRequiredService<ICurrentPrincipalAccessor>();
        return accessor.Change(new ClaimsPrincipal(new ClaimsIdentity()));
    }

    // Ejecuta la acción como el usuario indicado y dentro de una unidad de trabajo
    protected async Task<T> RunAsAsync<T>(Guid userId, Func<Task<T>> action, string? email = null)
    {
        using (LoginAs(userId, email))
        {
            return await WithUnitOfWorkAsync(action);
        }
    }

    protected async Task RunAsAsync(Guid userId, Func<Task> action, string? email = null)
    {
        using (LoginAs(userId, email))
        {
            await WithUnitOfWorkAsync(action);
        }
    }

    // Ejecuta la acción sin usuario y dentro de una unidad de trabajo
    protected async Task<T> RunAnonymousAsync<T>(Func<Task<T>> action)
    {
        using (LoginAnonymous())
        {
            return await WithUnitOfWorkAsync(action);
        }
    }

    protected async Task RunAnonymousAsync(Func<Task> action)
    {
        using (LoginAnonymous())
        {
            await WithUnitOfWorkAsync(action);
        }
    }
}
