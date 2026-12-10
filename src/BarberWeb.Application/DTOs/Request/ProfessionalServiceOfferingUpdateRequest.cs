using System.ComponentModel.DataAnnotations;

namespace BarberWeb.Application.DTOs.Request;

/// <summary>Substitui preço e duração de uma oferta. O serviço vem da rota e não muda.</summary>
public class ProfessionalServiceOfferingUpdateRequest
{
    [Range(typeof(decimal), "0.01", "9999.99", ErrorMessage = "Price must be between 0.01 and 9999.99.")]
    public decimal Price { get; set; }

    [Range(1, 1439, ErrorMessage = "Duration must be between 1 and 1439 minutes.")]
    public int DurationMinutes { get; set; }
}
