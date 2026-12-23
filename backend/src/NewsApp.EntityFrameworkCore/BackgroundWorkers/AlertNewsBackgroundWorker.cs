
using System;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;
using Volo.Abp.BackgroundWorkers;
using Volo.Abp.Threading;
using Volo.Abp.Domain.Repositories;
using Volo.Abp.Uow;
using NewsApp.Alerts;
using NewsApp.EntityFrameworkCore.Services;

// MailKit
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace NewsApp.EntityFrameworkCore.BackgroundWorkers
{
    public class AlertNewsBackgroundWorker : AsyncPeriodicBackgroundWorkerBase
    {
        private readonly ILogger<AlertNewsBackgroundWorker> _logger;
        private readonly IUnitOfWorkManager _unitOfWorkManager;

        public AlertNewsBackgroundWorker(
            AbpAsyncTimer timer,
            IServiceScopeFactory serviceScopeFactory,
            ILogger<AlertNewsBackgroundWorker> logger,
            IUnitOfWorkManager unitOfWorkManager)
            : base(timer, serviceScopeFactory)
        {
            _logger = logger;
            _unitOfWorkManager = unitOfWorkManager;

            Timer.Period = 60 * 60 * 1000; // 60 minutos
            //Timer.RunOnStart = true;
        }

        protected override async Task DoWorkAsync(
            PeriodicBackgroundWorkerContext workerContext)
        {
            _logger.LogInformation("Worker ejecutándose...");

            try
            {
                var serviceProvider = workerContext.ServiceProvider;

                // Obtener configuración de User Secrets o variables de entorno.
                var configuration = serviceProvider
                    .GetRequiredService<IConfiguration>();

                var senderEmail = configuration["Smtp:SenderEmail"];
                var senderPassword = configuration["Smtp:SenderPassword"];

                if (string.IsNullOrWhiteSpace(senderEmail) ||
                    string.IsNullOrWhiteSpace(senderPassword))
                {
                    _logger.LogError(
                        "No se encontraron las credenciales SMTP en la configuración."
                    );

                    return;
                }

                using (var uow = _unitOfWorkManager.Begin())
                {
                    var alertsRepo =
                        serviceProvider.GetRequiredService<IRepository<Alert, int>>();

                    var notificationRepo =
                        serviceProvider.GetRequiredService<IRepository<AlertNotification, int>>();

                    var newsApi =
                        serviceProvider.GetRequiredService<INewsApiClient>();

                    var alerts = await alertsRepo.GetListAsync();

                    foreach (var alert in alerts)
                    {
                        try
                        {
                            // Respetar el límite temporal del plan de NewsAPI.
                            var minimumAllowedDate =
                                DateTime.UtcNow.Date.AddDays(-29);

                            var fromDate = alert.LastSeenPublishedAt;

                            if (!fromDate.HasValue ||
                                fromDate.Value < minimumAllowedDate)
                            {
                                fromDate = minimumAllowedDate;
                            }

                            var articles = await newsApi.GetArticlesAsync(
                                alert.Keyword,
                                fromDate
                            );

                            var newArticles = articles
                                .Where(a =>
                                    a.PublishedAt.HasValue &&
                                    (alert.LastSeenPublishedAt == null ||
                                     a.PublishedAt > alert.LastSeenPublishedAt))
                                .OrderBy(a => a.PublishedAt)
                                .ToList();

                            _logger.LogInformation(
                                "Noticias encontradas para '{Keyword}': {Count}",
                                alert.Keyword,
                                newArticles.Count
                            );

                            if (!newArticles.Any())
                                continue;

                            var sb = new StringBuilder();

                            sb.AppendLine(
                                $"Nuevas noticias sobre \"{alert.Keyword}\":"
                            );

                            bool hasNewNotifications = false;

                            foreach (var article in newArticles)
                            {
                                if (string.IsNullOrWhiteSpace(article.Title) ||
                                    string.IsNullOrWhiteSpace(article.Url))
                                {
                                    continue;
                                }

                                // Evitar notificaciones duplicadas.
                                var exists = await notificationRepo.AnyAsync(n =>
                                    n.Url == article.Url &&
                                    n.AlertId == alert.Id);

                                if (exists)
                                    continue;

                                var title = article.Title.Length > 250
                                    ? article.Title.Substring(0, 250)
                                    : article.Title;

                                // Guardar notificación en la base de datos.
                                await notificationRepo.InsertAsync(
                                    new AlertNotification
                                    {
                                        AlertId = alert.Id,
                                        Title = title,
                                        Url = article.Url,
                                        PublishedAt = article.PublishedAt
                                    }
                                );

                                sb.AppendLine(
                                    $"{article.PublishedAt:yyyy-MM-dd HH:mm} - {title}"
                                );

                                sb.AppendLine(article.Url);
                                sb.AppendLine();

                                hasNewNotifications = true;
                            }

                            // Enviar correo solamente si hay notificaciones nuevas.
                            if (hasNewNotifications)
                            {
                                var message = new MimeMessage();

                                message.From.Add(
                                    new MailboxAddress("NewsApp", senderEmail)
                                );

                                message.To.Add(
                                    new MailboxAddress("", alert.UserEmail)
                                );

                                message.Subject =
                                    $"Noticias sobre {alert.Keyword}";

                                message.Body = new TextPart("plain")
                                {
                                    Text = sb.ToString()
                                };

                                using var client = new SmtpClient();

                                // Timeout de 15 segundos.
                                //client.Timeout = 15000;

                                try
                                {
                                    _logger.LogInformation(
                                        "Intentando conectar con Gmail SMTP..."
                                    );

                                    await client.ConnectAsync(
                                        "smtp.gmail.com",
                                        587,
                                        SecureSocketOptions.StartTls
                                    );

                                    _logger.LogInformation(
                                        "Conexión SMTP establecida correctamente."
                                    );

                                    _logger.LogInformation(
                                        "Mecanismos de autenticación SMTP disponibles: {Mechanisms}",
                                        string.Join(", ", client.AuthenticationMechanisms)
                                    );

                                    await client.AuthenticateAsync(
                                        senderEmail,
                                        senderPassword
                                    );

                                    _logger.LogInformation(
                                        "Autenticación SMTP exitosa."
                                    );

                                    await client.SendAsync(message);

                                    _logger.LogInformation(
                                        "Correo enviado correctamente a {Email}",
                                        alert.UserEmail
                                    );

                                    await client.DisconnectAsync(true);
                                }
                                catch (Exception mailEx)
                                {
                                    _logger.LogError(
                                        mailEx,
                                        "Error durante la conexión o envío del correo."
                                    );

                                    if (client.IsConnected)
                                    {
                                        try
                                        {
                                            await client.DisconnectAsync(true);
                                        }
                                        catch (Exception disconnectEx)
                                        {
                                            _logger.LogWarning(
                                                disconnectEx,
                                                "Error al cerrar la conexión SMTP."
                                            );
                                        }
                                    }
                                }
                            }

                            // Actualizar la última fecha procesada.
                            var latestDate = newArticles
                                .Max(a => a.PublishedAt);

                            if (latestDate.HasValue)
                            {
                                alert.LastSeenPublishedAt = latestDate.Value;

                                await alertsRepo.UpdateAsync(alert);
                            }
                        }
                        catch (Exception alertEx)
                        {
                            _logger.LogError(
                                alertEx,
                                "Error procesando la alerta '{Keyword}'.",
                                alert.Keyword
                            );
                        }
                    }

                    await uow.CompleteAsync();
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error general ejecutando AlertNewsBackgroundWorker."
                );
            }
        }
    }
}
