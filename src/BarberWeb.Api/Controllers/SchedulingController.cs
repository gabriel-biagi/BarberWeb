using BarberWeb.Api.Extensions;
using BarberWeb.Application.DTOs.Request;
using BarberWeb.Application.DTOs.Response;
using BarberWeb.Application.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BarberWeb.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class SchedulingController : ControllerBase
{
    private readonly ISchedulingHoursService _service;

    public SchedulingController(ISchedulingHoursService service)
    {
        _service = service;
    }

    /// <summary>
    /// Cria um agendamento. Data e horário são locais da barbearia; o cliente é identificado
    /// pelo email até existir autenticação.
    /// </summary>
    [HttpPost]
    [ProducesResponseType(typeof(SchedulingResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> PostAsync([FromBody] SchedulingRequest request)
    {
        var response = await _service.CreateAsync(request);

        if (response.IsFailure)
            return this.ToProblem(response);

        // Ainda não há GET por id de agendamento para montar o Location.
        return StatusCode(StatusCodes.Status201Created, response.Value);
    }
}
