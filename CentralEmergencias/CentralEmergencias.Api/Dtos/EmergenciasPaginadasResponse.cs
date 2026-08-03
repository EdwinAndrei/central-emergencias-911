namespace CentralEmergencias.Api.Dtos;

public sealed class EmergenciasPaginadasResponse
{
    public IReadOnlyList<EmergenciaResumenResponse> Emergencias
    {
        get;
        set;
    } = [];

    public long TotalRegistros { get; set; }

    public int PaginaActual { get; set; }

    public int TamanoPagina { get; set; }

    public int TotalPaginas { get; set; }

    public bool TienePaginaAnterior =>
        PaginaActual > 1;

    public bool TienePaginaSiguiente =>
        PaginaActual < TotalPaginas;
}
