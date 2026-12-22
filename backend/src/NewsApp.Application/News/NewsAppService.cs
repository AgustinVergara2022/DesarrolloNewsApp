using System.Collections.Generic;
using System.Linq;
using System;
using System.Threading.Tasks;
using NewsApp.News;
using Volo.Abp.Application.Services;
using Volo.Abp.Domain.Repositories;
using Volo.Abp;
using Volo.Abp.Authorization;
using Microsoft.AspNetCore.Authorization;


namespace NewsApp.News
{
    public class NewsAppService : ApplicationService, NewsApp.News.INewsAppService
    {
        private readonly IRepository<News, int> _newsRepository;

        public NewsAppService(IRepository<News, int> newsRepository)
        {
            _newsRepository = newsRepository;
        }

        public async Task<List<NewsDto>> SearchAsync(string query)
        {
            if (string.IsNullOrWhiteSpace(query))
            {
                return new List<NewsDto>();
            }

            // Busca por título o contenido que contengan la query
            var items = await _newsRepository.GetListAsync(n => n.Title.Contains(query) || n.Content.Contains(query));

            return items.Select(n => new NewsDto
            {
                Id = n.Id,
                Title = n.Title,
                Content = n.Content,
                Author = n.Author,
                PublishedAt = n.PublishedAt
            }).ToList();
        }

        // Guarda una noticia elegida desde la búsqueda externa (o reutiliza una igual) y devuelve su Id real
        [Authorize]
        public async Task<NewsDto> SaveExternalAsync(NewsDto input)
        {
            if (!CurrentUser.IsAuthenticated)
            {
                throw new AbpAuthorizationException("Authentication is required.");
            }

            if (string.IsNullOrWhiteSpace(input.Title))
            {
                throw new UserFriendlyException("La noticia no tiene título.");
            }

            // Evitar duplicados: misma noticia = mismo título y misma fecha de publicación
            var matches = await _newsRepository.GetListAsync(
                n => n.Title == input.Title && n.PublishedAt == input.PublishedAt);
            var entity = matches.FirstOrDefault();

            if (entity == null)
            {
                entity = await _newsRepository.InsertAsync(new News
                {
                    Title = input.Title,
                    Content = input.Content ?? string.Empty,
                    Author = input.Author,
                    PublishedAt = input.PublishedAt
                }, autoSave: true);
            }

            return new NewsDto
            {
                Id = entity.Id,
                Title = entity.Title,
                Content = entity.Content,
                Author = entity.Author,
                PublishedAt = entity.PublishedAt
            };
        }
    }
}