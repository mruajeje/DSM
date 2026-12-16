using CarGo.Domain.Enums;

namespace CarGo.Web.ViewModels;

// Pantallas "Mis viajes" y "Vista previa" (mockups de viajes pendientes / realizados).

// Un viaje de la lista, visto desde el papel que tiene el usuario en él
public sealed class MiViajeItemViewModel
{
    public int ViajeId { get; set; }
    public string Origen { get; set; } = string.Empty;
    public string Destino { get; set; } = string.Empty;
    public DateTime FechaHoraSalida { get; set; }
    public EstadoViaje EstadoViaje { get; set; }
    public double Precio { get; set; }
    public EnumMoneda Moneda { get; set; }
    public string ConductorNombre { get; set; } = string.Empty;

    // true si el usuario conduce el viaje; false si va de pasajero
    public bool SoyConductor { get; set; }

    // Datos de la reserva cuando el usuario va de pasajero
    public int? ReservaId { get; set; }
    public EstadoReserva? EstadoReserva { get; set; }
    public int PlazasReservadas { get; set; }
    public EstadoPago? EstadoPago { get; set; }

    // Datos del viaje cuando el usuario conduce
    public int PlazasLibres { get; set; }
    public int SolicitudesPendientes { get; set; }

    // Valor que usa el desplegable "Filtrar por"
    public string Filtro => SoyConductor
        ? "conductor"
        : EstadoReserva == CarGo.Domain.Enums.EstadoReserva.Pendiente ? "pasajero pendiente" : "pasajero aceptada";

    public string Ruta => $"{Origen} → {Destino}";

    public string PrecioTexto => Moneda == EnumMoneda.USD ? $"{Precio:0.00} $" : $"{Precio:0.00} €";

    // Texto corto del estado para la etiqueta de color
    public string EstadoTexto => SoyConductor
        ? (SolicitudesPendientes > 0 ? $"{SolicitudesPendientes} solicitud(es)" : "Publicado por ti")
        : EstadoReserva switch
        {
            CarGo.Domain.Enums.EstadoReserva.Pendiente => "Reserva pendiente",
            CarGo.Domain.Enums.EstadoReserva.Aceptada when EstadoPago == CarGo.Domain.Enums.EstadoPago.Completado => "Pagado",
            CarGo.Domain.Enums.EstadoReserva.Aceptada => "Reserva aceptada",
            _ => EstadoReserva?.ToString() ?? string.Empty
        };

    // Clase de color de la etiqueta (amarillo pendiente, verde aceptada, morado conductor)
    public string EstadoClase => SoyConductor
        ? "cg-chip--plum"
        : EstadoReserva == CarGo.Domain.Enums.EstadoReserva.Pendiente ? "cg-chip--warn" : "cg-chip--ok";
}

public sealed class MisViajesViewModel
{
    public List<MiViajeItemViewModel> Pendientes { get; set; } = new();
    public List<MiViajeItemViewModel> Realizados { get; set; } = new();
}

// Pantalla "Vista previa" de un viaje pendiente
public sealed class ViajeVistaPreviaViewModel
{
    public MiViajeItemViewModel Viaje { get; set; } = new();
    public string? Observaciones { get; set; }
    public bool PermiteMascotas { get; set; }
    public bool PermiteEquipaje { get; set; }

    // Coche principal del conductor (si tiene)
    public string? CocheNombre { get; set; }
    public string? CocheColor { get; set; }
    public string? CocheMatricula { get; set; }
    public int? CochePlazas { get; set; }
    public int? CocheMaletas { get; set; }
    public int? CocheAnyo { get; set; }
    public int? CocheId { get; set; }
    public EstadoVerificacion? CocheEstadoComprobante { get; set; }
}
