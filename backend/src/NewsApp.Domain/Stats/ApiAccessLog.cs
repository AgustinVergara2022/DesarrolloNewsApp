using System;
using System.ComponentModel.DataAnnotations;
using Volo.Abp.Domain.Entities;

namespace NewsApp.Stats
{
    // Registro de cada consulta que la aplicación hace a NewsAPI
    public class ApiAccessLog : Entity<int>
    {
        public DateTime RequestedAt { get; set; }

        [MaxLength(100)]
        public string Endpoint { get; set; } = string.Empty;

        [MaxLength(250)]
        public string? Query { get; set; }

        // 0 = no hubo respuesta (error de red)
        public int StatusCode { get; set; }
    }
}