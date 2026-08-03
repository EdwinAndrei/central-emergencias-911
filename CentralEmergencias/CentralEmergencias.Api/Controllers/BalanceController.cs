using CentralEmergencias.Api.Dtos;
using CentralEmergencias.Api.Services;
using Microsoft.AspNetCore.Mvc;

namespace CentralEmergencias.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public sealed class BalanceController : ControllerBase
{
    private readonly IBalanceService _balanceService;

    public BalanceController(
        IBalanceService balanceService)
    {
        _balanceService = balanceService;
    }

    // GET /api/balance
    [HttpGet]
    [ProducesResponseType(
        typeof(IReadOnlyList<BalanceDistritoResponse>),
        StatusCodes.Status200OK)]
    public async Task<IActionResult> ObtenerTodos(
        CancellationToken cancellationToken)
    {
        var balances =
            await _balanceService.ObtenerTodosAsync(
                cancellationToken);

        return Ok(balances);
    }

    // GET /api/balance/DISTRITO-CENTRAL
    [HttpGet("{distritoId}")]
    [ProducesResponseType(
        typeof(BalanceDistritoResponse),
        StatusCodes.Status200OK)]
    [ProducesResponseType(
        StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ObtenerPorDistrito(
        string distritoId,
        CancellationToken cancellationToken)
    {
        var balance =
            await _balanceService.ObtenerPorDistritoAsync(
                distritoId,
                cancellationToken);

        if (balance is null)
        {
            return NotFound(new
            {
                mensaje =
                    "No se encontró el distrito solicitado.",

                distritoId
            });
        }

        return Ok(balance);
    }
}