using CentralEmergencias.Api.Dtos;
using CentralEmergencias.Shared.Enums;
using CentralEmergencias.Shared.Models;

namespace CentralEmergencias.Api.Services;

public sealed class GeneradorEmergencias : IGeneradorEmergencias
{
    private static readonly string[] Distritos =
    {
        "DISTRITO-CENTRAL",
        "DISTRITO-NORTE",
        "DISTRITO-SUR",
        "DISTRITO-ESTE",
        "DISTRITO-OESTE"
    };

    public List<EventoEmergencia> GenerarLote(
        GenerarLoteRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        
        var eventos = new List<EventoEmergencia>(
            request.Cantidad);

        for (var i = 0; i < request.Cantidad; i++)
        {
            eventos.Add(CrearEvento(request));
        }

        return eventos;
    }

    private static EventoEmergencia CrearEvento(
        GenerarLoteRequest request)
    {
        var distrito = string.IsNullOrWhiteSpace(
            request.DistritoId)
                ? ElegirDistritoPonderado()
                : request.DistritoId
                    .Trim()
                    .ToUpperInvariant();

        return request.Escenario switch
        {
            EscenarioSimulacion.AccidenteMasivo =>
                CrearAccidenteMasivo(distrito),

            EscenarioSimulacion.Tormenta =>
                CrearEventoTormenta(distrito),

            EscenarioSimulacion.EventoMasivo =>
                CrearEventoMasivo(distrito),

            EscenarioSimulacion.Aleatorio =>
                CrearEventoAleatorio(distrito),

            _ =>
                CrearEventoAleatorio(distrito)
        };
    }

    private static EventoEmergencia CrearAccidenteMasivo(
        string distrito)
    {
        var prioridad =
            Random.Shared.Next(100) < 45
                ? PrioridadEmergencia.Critica
                : PrioridadEmergencia.Alta;

        var servicios = new List<ServicioEmergencia>
        {
            ServicioEmergencia.Ambulancia,
            ServicioEmergencia.Policia,
            ServicioEmergencia.Bomberos
        };

        return CrearEventoBase(
            distrito,
            TipoEmergencia.AccidenteVial,
            prioridad,
            servicios,
            Random.Shared.Next(1, 21),
            "Accidente múltiple con varios vehículos involucrados.");
    }

    private static EventoEmergencia CrearEventoTormenta(
        string distrito)
    {
        var prioridad =
            Random.Shared.Next(100) < 30
                ? PrioridadEmergencia.Critica
                : PrioridadEmergencia.Alta;

        var servicios = new List<ServicioEmergencia>
        {
            ServicioEmergencia.Rescate,
            ServicioEmergencia.Bomberos,
            ServicioEmergencia.Ambulancia
        };

        return CrearEventoBase(
            distrito,
            TipoEmergencia.DesastreNatural,
            prioridad,
            servicios,
            Random.Shared.Next(0, 9),
            "Emergencia relacionada con tormenta, inundación o derrumbe.");
    }

    private static EventoEmergencia CrearEventoMasivo(
        string distrito)
    {
        var tipo = Random.Shared.Next(3) switch
        {
            0 => TipoEmergencia.EmergenciaMedica,
            1 => TipoEmergencia.Violencia,
            _ => TipoEmergencia.AccidenteVial
        };

        var servicios = new List<ServicioEmergencia>
        {
            ServicioEmergencia.Ambulancia,
            ServicioEmergencia.Policia
        };

        return CrearEventoBase(
            distrito,
            tipo,
            PrioridadEmergencia.Alta,
            servicios,
            Random.Shared.Next(0, 11),
            "Incidente ocurrido durante un evento con alta concentración de personas.");
    }

    private static EventoEmergencia CrearEventoAleatorio(
        string distrito)
    {
        var tipos = Enum.GetValues<TipoEmergencia>();

        var tipo = tipos[
            Random.Shared.Next(tipos.Length)];

        var prioridad = Random.Shared.Next(100) switch
        {
            < 45 => PrioridadEmergencia.Media,
            < 75 => PrioridadEmergencia.Alta,
            < 90 => PrioridadEmergencia.Baja,
            _ => PrioridadEmergencia.Critica
        };

        return CrearEventoBase(
            distrito,
            tipo,
            prioridad,
            ObtenerServicios(tipo),
            ObtenerCantidadHeridos(tipo),
            ObtenerDescripcion(tipo));
    }

    private static EventoEmergencia CrearEventoBase(
        string distrito,
        TipoEmergencia tipo,
        PrioridadEmergencia prioridad,
        List<ServicioEmergencia> servicios,
        int cantidadHeridos,
        string descripcion)
    {
        return new EventoEmergencia
        {
            IdEvento = Guid.NewGuid(),

            NumeroReporte = GenerarNumeroReporte(),

            FechaHoraUtc = DateTime.UtcNow,

            DistritoId = distrito,

            Tipo = tipo,

            Prioridad = prioridad,

            ServiciosRequeridos = servicios,

            CantidadHeridos = cantidadHeridos,

            Descripcion = descripcion,

            Estado = EstadoEmergencia.Recibida,

            Origen = OrigenEvento.Lote,

            Ubicacion = CrearUbicacion(distrito),

            Reportante = null
        };
    }

    private static UbicacionEmergencia CrearUbicacion(
        string distrito)
    {
        return new UbicacionEmergencia
        {
            Direccion =
                $"Sector {Random.Shared.Next(1, 100)}, {distrito}",

            Ciudad = "Tegucigalpa",

            Latitud =
                14.00 +
                Random.Shared.NextDouble() * 0.20,

            Longitud =
                -87.30 +
                Random.Shared.NextDouble() * 0.20
        };
    }

    private static string GenerarNumeroReporte()
    {
        var codigo = Guid.NewGuid()
            .ToString("N")[..6]
            .ToUpperInvariant();

        return
            $"EMG-{DateTime.UtcNow:yyyyMMddHHmmss}-{codigo}";
    }

    private static string ElegirDistritoPonderado()
    {
        var valor = Random.Shared.Next(100);

        // Distrito Central: aproximadamente 45 %.
        if (valor < 45)
        {
            return Distritos[0];
        }

        // Distrito Norte: aproximadamente 20 %.
        if (valor < 65)
        {
            return Distritos[1];
        }

        // Distrito Sur: aproximadamente 15 %.
        if (valor < 80)
        {
            return Distritos[2];
        }

        // Distrito Este: aproximadamente 12 %.
        if (valor < 92)
        {
            return Distritos[3];
        }

        // Distrito Oeste: aproximadamente 8 %.
        return Distritos[4];
    }

    private static List<ServicioEmergencia> ObtenerServicios(
        TipoEmergencia tipo)
    {
        return tipo switch
        {
            TipoEmergencia.AccidenteVial =>
                new List<ServicioEmergencia>
                {
                    ServicioEmergencia.Ambulancia,
                    ServicioEmergencia.Policia
                },

            TipoEmergencia.Incendio =>
                new List<ServicioEmergencia>
                {
                    ServicioEmergencia.Bomberos,
                    ServicioEmergencia.Ambulancia
                },

            TipoEmergencia.Robo =>
                new List<ServicioEmergencia>
                {
                    ServicioEmergencia.Policia
                },

            TipoEmergencia.Violencia =>
                new List<ServicioEmergencia>
                {
                    ServicioEmergencia.Policia,
                    ServicioEmergencia.Ambulancia
                },

            TipoEmergencia.EmergenciaMedica =>
                new List<ServicioEmergencia>
                {
                    ServicioEmergencia.Ambulancia
                },

            TipoEmergencia.DesastreNatural =>
                new List<ServicioEmergencia>
                {
                    ServicioEmergencia.Rescate,
                    ServicioEmergencia.Bomberos
                },

            _ =>
                new List<ServicioEmergencia>
                {
                    ServicioEmergencia.Policia
                }
        };
    }

    private static int ObtenerCantidadHeridos(
        TipoEmergencia tipo)
    {
        return tipo switch
        {
            TipoEmergencia.AccidenteVial =>
                Random.Shared.Next(0, 8),

            TipoEmergencia.Incendio =>
                Random.Shared.Next(0, 6),

            TipoEmergencia.EmergenciaMedica =>
                Random.Shared.Next(1, 4),

            TipoEmergencia.DesastreNatural =>
                Random.Shared.Next(0, 12),

            TipoEmergencia.Violencia =>
                Random.Shared.Next(0, 5),

            TipoEmergencia.Robo =>
                Random.Shared.Next(0, 2),

            _ =>
                Random.Shared.Next(0, 3)
        };
    }

    private static string ObtenerDescripcion(
        TipoEmergencia tipo)
    {
        return tipo switch
        {
            TipoEmergencia.AccidenteVial =>
                "Accidente vehicular reportado por un ciudadano.",

            TipoEmergencia.Incendio =>
                "Incendio reportado en una edificación o terreno.",

            TipoEmergencia.Robo =>
                "Reporte de robo o actividad sospechosa.",

            TipoEmergencia.EmergenciaMedica =>
                "Persona que requiere atención médica inmediata.",

            TipoEmergencia.Violencia =>
                "Situación de violencia que requiere intervención policial.",

            TipoEmergencia.DesastreNatural =>
                "Emergencia provocada por un fenómeno natural.",

            _ =>
                "Situación de emergencia pendiente de clasificación."
        };
    }
}
