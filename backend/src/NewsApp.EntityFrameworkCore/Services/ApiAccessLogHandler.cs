using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using NewsApp.Stats;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;

namespace NewsApp.EntityFrameworkCore.Services
{
    // Registra cada consulta que sale hacia NewsAPI (buscador y worker de alertas)
    public class ApiAccessLogHandler : DelegatingHandler
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ApiAccessLogHandler> _logger;

        public ApiAccessLogHandler(
            IServiceScopeFactory scopeFactory,
            ILogger<ApiAccessLogHandler> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var statusCode = 0;

            try
            {
                var response = await base.SendAsync(request, cancellationToken);
                statusCode = (int)response.StatusCode;
                return response;
            }
            finally
            {
                await SaveAsync(request, statusCode);
            }
        }

        private async Task SaveAsync(HttpRequestMessage request, int statusCode)
        {
            try
            {
                var uri = request.RequestUri;
                var query = uri != null
                    ? HttpUtility.ParseQueryString(uri.Query)["q"]
                    : null;

                using var scope = _scopeFactory.CreateScope();
                var uowManager = scope.ServiceProvider.GetRequiredService<IUnitOfWorkManager>();
                var repository = scope.ServiceProvider.GetRequiredService<IRepository<ApiAccessLog, int>>();

                // Unidad de trabajo propia: no depende de la del worker ni de la petición web
                using var uow = uowManager.Begin(requiresNew: true, isTransactional: false);

                await repository.InsertAsync(new ApiAccessLog
                {
                    RequestedAt = DateTime.UtcNow,
                    Endpoint = Truncate(uri?.AbsolutePath, 100) ?? string.Empty,
                    Query = Truncate(query, 250),
                    StatusCode = statusCode
                }, autoSave: true);

                await uow.CompleteAsync();
            }
            catch (Exception ex)
            {
                // Registrar nunca debe romper la consulta a NewsAPI
                _logger.LogWarning(ex, "No se pudo registrar el acceso a NewsAPI.");
            }
        }

        private static string? Truncate(string? value, int max)
        {
            if (value == null)
            {
                return null;
            }

            return value.Length > max ? value.Substring(0, max) : value;
        }
    }
}