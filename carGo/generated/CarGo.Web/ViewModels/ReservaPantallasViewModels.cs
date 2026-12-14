using CarGo.Domain.Enums;

namespace CarGo.Web.ViewModels;

// Modelos de las pantallas "Mis reservas", "Buscar reservas" y "Detalles de la reserva".
// Archivo nuevo: HARIA no lo genera.

/// <summary>
/// Datos que necesita el parcial _TablaReservas para pintar una lista de reservas con sus botones.
/// Se usa en "Mis reservas" (dos o tres listas) y en los resultados de la búsqueda.
/// </summary>
public sealed class ReservaTablaModel
{
    public List<ReservaViewModel> Reservas { get; set; } = new();
    public int UsuarioId { get; set; }
    /// <summary>Reservas de viajes que conduce el usuario (en ellas puede aceptar o rechazar).</summary>
    public HashSet<int> ReservasQueConduzco { get; set; } = new();
    public Dictionary<int, EstadoPago> EstadoPago { get; set; } = new();
    public Dictionary<int, int> PagoId { get; set; } = new();
    /// <summary>Texto "Origen - Destino" del viaje de cada reserva.</summary>
    public Dictionary<int, string> Ruta { get; set; } = new();
    /// <summary>Columna extra "Pasajero" de la lista de conductor.</summary>
    public bool ColumnasConductor { get; set; }
    /// <summary>Texto del botón que abre el detalle ("Detalles" o "Ver").</summary>
    public string TextoVer { get; set; } = "Detalles";
    /// <summary>Mensaje si la lista está vacía.</summary>
    public string Vacio { get; set; } = "No hay reservas.";
    /// <summary>Dirección a la que se vuelve después de pulsar un botón (la pantalla actual).</summary>
    public string Volver { get; set; } = "/Reserva/Gestionar";
}

/// <summary>Pantalla de detalle de una reserva (y "Ver motivo" si está rechazada).</summary>
public sealed class ReservaDetalleViewModel
{
    public int Id { get; set; }
    public int ViajeId { get; set; }
    public string OrigenCiudad { get; set; } = string.Empty;
    public string OrigenDireccion { get; set; } = string.Empty;
    public string DestinoCiudad { get; set; } = string.Empty;
    public string DestinoDireccion { get; set; } = string.Empty;
    public double OrigenLat { get; set; }
    public double OrigenLng { get; set; }
    public double DestinoLat { get; set; }
    public double DestinoLng { get; set; }

    public bool PermiteMascotas { get; set; }
    public bool PermiteEquipaje { get; set; }
    public int PlazasReservadas { get; set; }
    public int PlazasDisponibles { get; set; }
    public DateTime FechaHoraSalida { get; set; }
    public DateTime FechaSolicitud { get; set; }

    public EstadoViaje EstadoViaje { get; set; }
    public EstadoReserva EstadoReserva { get; set; }
    public EstadoPago? EstadoPago { get; set; }
    public int? PagoId { get; set; }
    public string? MotivoRechazo { get; set; }
    public string? IdTransaccion { get; set; }
    public DateTime? FechaPago { get; set; }

    /// <summary>
    /// True cuando se abre desde "Mis pagos" (Pago/Details): se ven los datos del pago
    /// (ID de reserva, transacción, fecha del pago, total pagado o reembolsado).
    /// </summary>
    public bool VistaPago { get; set; }
    /// <summary>A dónde lleva el botón "Volver".</summary>
    public string VolverUrl { get; set; } = "/Reserva/Gestionar";

    public double PrecioTotal { get; set; }
    public EnumMoneda Moneda { get; set; } = EnumMoneda.EUR;

    public string ConductorNombre { get; set; } = string.Empty;
    public string? ConductorAvatarUrl { get; set; }
    public double? ConductorValoracion { get; set; }
    public string PasajeroNombre { get; set; } = string.Empty;
    /// <summary>Pasajeros confirmados del viaje (reservas aceptadas).</summary>
    public List<PasajeroResumen> Pasajeros { get; set; } = new();

    /// <summary>"pasajero", "conductor" o "admin": decide qué botones salen.</summary>
    public string Papel { get; set; } = "admin";

    public bool EsRechazada => EstadoReserva == EstadoReserva.Rechazada;
    public bool SinPagar => EstadoPago is null || EstadoPago == CarGo.Domain.Enums.EstadoPago.Pendiente;
}

public sealed record PasajeroResumen(string Nombre, string? AvatarUrl);
