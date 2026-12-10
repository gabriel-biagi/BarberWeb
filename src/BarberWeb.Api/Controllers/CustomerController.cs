using System.ComponentModel.DataAnnotations;
using BarberWeb.Api.Extensions;
using BarberWeb.Application.DTOs.Request;
using BarberWeb.Application.DTOs.Response;
using BarberWeb.Application.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace BarberWeb.Api.Controllers;

[Route("api/[controller]")]
[ApiController]
public class CustomerController : ControllerBase
{
    private readonly ICustomerService _service;

    public CustomerController(ICustomerService service)
    {
        _service = service;
    }

    [HttpGet("{id:int}", Name = "GetCustomerByIdAsync")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByIdAsync([Range(1, int.MaxValue, ErrorMessage = "Id must be greater than zero.")] int id)
    {
        var response = await _service.GetByIdAsync(id);

        if (response.IsFailure)
            return this.ToProblem(response);

        return Ok(response.Value);
    }

    /// <summary>
    /// Busca o cliente pelo email. Provisório até existir autenticação: o email vai na URL
    /// (e, portanto, nos logs) e o endpoint revela se um email está cadastrado.
    /// </summary>
    [HttpGet("by-email")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetByEmailAsync(
        [FromQuery, Required(ErrorMessage = "Email is required."), EmailAddress(ErrorMessage = "Email is not a valid email address.")] string email)
    {
        var response = await _service.GetByEmailAsync(email);

        if (response.IsFailure)
            return this.ToProblem(response);

        return Ok(response.Value);
    }

    [HttpGet]
    [ProducesResponseType(typeof(List<CustomerResponse>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetAllAsync()
    {
        var response = await _service.GetAllAsync();

        if (response.IsFailure)
            return this.ToProblem(response);

        return Ok(response.Value);
    }

    [HttpPost]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PostAsync([FromBody] CustomerRequest request)
    {
        var response = await _service.CreateAsync(request);

        if (response.IsFailure)
            return this.ToProblem(response);

        return CreatedAtRoute("GetCustomerByIdAsync", new { id = response.Value.Id }, response.Value);
    }

    /// <summary>Substitui nome, email e telefone do cliente (todos obrigatórios).</summary>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(CustomerResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> PutAsync(
        [Range(1, int.MaxValue, ErrorMessage = "Id must be greater than zero.")] int id,
        [FromBody] CustomerRequest request)
    {
        var response = await _service.UpdateAsync(id, request);

        if (response.IsFailure)
            return this.ToProblem(response);

        return Ok(response.Value);
    }

    /// <summary>
    /// Desativa o cliente de forma permanente (exclusão lógica, sem reativação).
    /// Com agendamentos futuros, retorna 422 informando a quantidade; repita com confirm=true
    /// para cancelá-los automaticamente e concluir a desativação.
    /// </summary>
    [HttpDelete("{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> DeleteAsync(
        [Range(1, int.MaxValue, ErrorMessage = "Id must be greater than zero.")] int id,
        [FromQuery] bool confirm = false)
    {
        var response = await _service.DeleteAsync(id, confirm);

        if (response.IsFailure)
            return this.ToProblem(response);

        return NoContent();
    }
}
