using System.ComponentModel.DataAnnotations;
using BarberWeb.Api.Extensions;
using BarberWeb.Application.DTOs.Request;
using BarberWeb.Application.DTOs.Response;
using BarberWeb.Application.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BarberWeb.Api.Controllers;

/// <summary>Serviços oferecidos por um profissional, com preço e duração próprios.</summary>
[Route("api/professional/{professionalId:int}/services")]
[ApiController]
public class ProfessionalServiceOfferingController : ControllerBase
{
    private const string IdMessage = "Id must be greater than zero.";

    private readonly IProfessionalServiceOfferingService _service;

    public ProfessionalServiceOfferingController(IProfessionalServiceOfferingService service)
    {
        _service = service;
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<ProfessionalServiceOfferingResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAllAsync([Range(1, int.MaxValue, ErrorMessage = IdMessage)] int professionalId)
    {
        var response = await _service.GetByProfessionalAsync(professionalId);

        if (response.IsFailure)
            return this.ToProblem(response);

        return Ok(response.Value);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ProfessionalServiceOfferingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PostAsync(
        [Range(1, int.MaxValue, ErrorMessage = IdMessage)] int professionalId,
        [FromBody] ProfessionalServiceOfferingRequest request)
    {
        var response = await _service.CreateAsync(professionalId, request);

        if (response.IsFailure)
            return this.ToProblem(response);

        // Ainda não há GET de uma oferta específica para montar o Location.
        return StatusCode(StatusCodes.Status201Created, response.Value);
    }

    /// <summary>Substitui preço e duração da oferta (ambos obrigatórios).</summary>
    [HttpPut("{serviceId:int}")]
    [ProducesResponseType(typeof(ProfessionalServiceOfferingResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> PutAsync(
        [Range(1, int.MaxValue, ErrorMessage = IdMessage)] int professionalId,
        [Range(1, int.MaxValue, ErrorMessage = IdMessage)] int serviceId,
        [FromBody] ProfessionalServiceOfferingUpdateRequest request)
    {
        var response = await _service.UpdateAsync(professionalId, serviceId, request);

        if (response.IsFailure)
            return this.ToProblem(response);

        return Ok(response.Value);
    }

    /// <summary>
    /// Desativa a oferta (exclusão lógica). Com agendamentos futuros, retorna 422 informando a quantidade;
    /// repita com confirm=true para cancelá-los automaticamente e concluir a desativação.
    /// </summary>
    [HttpDelete("{serviceId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DeleteAsync(
        [Range(1, int.MaxValue, ErrorMessage = IdMessage)] int professionalId,
        [Range(1, int.MaxValue, ErrorMessage = IdMessage)] int serviceId,
        [FromQuery] bool confirm = false)
    {
        var response = await _service.DeleteAsync(professionalId, serviceId, confirm);

        if (response.IsFailure)
            return this.ToProblem(response);

        return NoContent();
    }
}
