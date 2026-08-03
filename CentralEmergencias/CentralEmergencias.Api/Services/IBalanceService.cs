using CentralEmergencias.Api.Dtos;

namespace CentralEmergencias.Api.Services;

public interface IBalanceService
{
    Task<IReadOnlyList<BalanceDistritoResponse>>
        ObtenerTodosAsync(
            CancellationToken cancellationToken = default);

    Task<BalanceDistritoResponse?>
        ObtenerPorDistritoAsync(
            string distritoId,
            CancellationToken cancellationToken = default);
}