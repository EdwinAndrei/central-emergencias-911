using CentralEmergencias.Api.Dtos;
using CentralEmergencias.Shared.Models;

namespace CentralEmergencias.Api.Services;

public interface IEmergenciasConsultaService
{
    Task<EmergenciasPaginadasResponse> ObtenerAsync(
        ConsultarEmergenciasRequest request,
        CancellationToken cancellationToken = default);

    Task<EventoEmergencia?> ObtenerPorNumeroReporteAsync(
        string numeroReporte,
        CancellationToken cancellationToken = default);
}
