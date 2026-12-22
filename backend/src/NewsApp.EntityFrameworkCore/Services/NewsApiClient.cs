
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading.Tasks;

namespace NewsApp.EntityFrameworkCore.Services
{
    public class NewsApiClient : INewsApiClient
    {
        private readonly HttpClient _http;

        public NewsApiClient(IHttpClientFactory httpClientFactory)
        {
            _http = httpClientFactory.CreateClient("NewsApi");
        }

        public async Task<IList<NewsArticle>> GetArticlesAsync(
            string query,
            DateTime? from = null)
        {
            // PRUEBA: consultamos sin el parámetro "from".
            var url = $"everything?q={Uri.EscapeDataString(query)}&pageSize=20&sortBy=publishedAt";

            Console.WriteLine("URL NewsAPI: " + url);

            var response = await _http.GetAsync(url);

            var responseBody = await response.Content.ReadAsStringAsync();

            Console.WriteLine($"URL final: {response.RequestMessage?.RequestUri}");
            Console.WriteLine($"Status: {(int)response.StatusCode} {response.StatusCode}");
            Console.WriteLine($"Response: {responseBody}");

            if (!response.IsSuccessStatusCode)
            {
                throw new HttpRequestException(
                    $"Error de NewsAPI: {(int)response.StatusCode} - {response.StatusCode}. " +
                    $"URL: {response.RequestMessage?.RequestUri}. " +
                    $"Respuesta: {responseBody}"
                );
            }

            var resp = System.Text.Json.JsonSerializer.Deserialize<NewsApiResponse>(
                responseBody,
                new System.Text.Json.JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                }
            );

            var list = new List<NewsArticle>();

            if (resp?.Articles != null)
            {
                foreach (var article in resp.Articles)
                {
                    list.Add(new NewsArticle(
                        article.Title,
                        article.Description,
                        article.Url,
                        article.PublishedAt
                    ));
                }
            }

            return list;
        }

        private class NewsApiResponse
        {
            public string Status { get; set; } = null!;
            public int TotalResults { get; set; }
            public Article[] Articles { get; set; } = Array.Empty<Article>();
        }

        private class Article
        {
            public string Title { get; set; } = null!;
            public string? Description { get; set; }
            public string Url { get; set; } = null!;
            public DateTime? PublishedAt { get; set; }
        }
    }
}
