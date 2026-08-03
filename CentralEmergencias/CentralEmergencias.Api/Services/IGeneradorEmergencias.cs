using CentralEmergencias.Api.Dtos;

using CentralEmergencias.Shared.Models;


namespace CentralEmergencias.Api.Services;

public interface IGeneradorEmergencias
{
    List<EventoEmergencia> GenerarLote(
        GenerarLoteRequest request);
}
