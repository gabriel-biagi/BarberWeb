using System.ComponentModel.DataAnnotations;

namespace BarberWeb.Application.DTOs.Request;

/// <summary>Liga um serviço do catálogo ao profissional, com preço e duração próprios.</summary>
public class ProfessionalServiceOfferingRequest
{
    [Range(1, int.MaxValue, ErrorMessage = "ServiceId must be greater than zero.")]
    public int ServiceId { get; set; }

    [Range(typeof(decimal), "0.01", "9999.99", ErrorMessage = "Price must be between 0.01 and 9999.99.")]
    public decimal Price { get; set; }

    /// <summary>Duração em minutos (menos de 24h, mesmo limite do cálculo de horários disponíveis).</summary>
    [Range(1, 1439, ErrorMessage = "Duration must be between 1 and 1439 minutes.")]
    public int DurationMinutes { get; set; }
}
