using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

namespace CarGo.Web.ViewModels;

// ViewModels y utilidades de las pantallas móviles (Mis mensajes, Chat, Reservar, Pagar).
// Archivo nuevo: HARIA no lo regenera.

/// <summary>Tarjeta de la lista "Mis mensajes": una por viaje (chat grupal).</summary>
public sealed class ConversacionItemViewModel
{
    public int ViajeId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string VistaPrevia { get; set; } = string.Empty;
    public DateTime? UltimoEnvio { get; set; }
    public string? AvatarUrl { get; set; }

    /// <summary>True si el último mensaje es de otra persona y no se ha abierto el chat desde entonces.</summary>
    public bool SinLeer { get; set; }
}

public sealed class ChatMensajeViewModel
{
    public int Id { get; set; }
    public string Contenido { get; set; } = string.Empty;
    public DateTime FechaHora { get; set; }
    public bool EsMio { get; set; }
    public string RemitenteNombre { get; set; } = string.Empty;
    public bool RemitenteEsConductor { get; set; }
}

public sealed class ChatViewModel
{
    public int ViajeId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Subtitulo { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public List<ChatMensajeViewModel> Mensajes { get; set; } = new();

    /// <summary>False si el viaje está cancelado: el chat se puede leer pero no escribir.</summary>
    public bool PuedeEscribir { get; set; } = true;
}

public sealed class ReservarViewModel
{
    public int ViajeId { get; set; }
    public DateTime FechaHoraSalida { get; set; }

    public string OrigenCiudad { get; set; } = string.Empty;
    public string OrigenDireccion { get; set; } = string.Empty;
    public string DestinoCiudad { get; set; } = string.Empty;
    public string DestinoDireccion { get; set; } = string.Empty;

    public bool PermiteMascotas { get; set; }
    public bool PermiteEquipaje { get; set; }
    public string? Observaciones { get; set; }

    public int ConductorId { get; set; }
    public string ConductorNombre { get; set; } = string.Empty;
    public string? ConductorAvatarUrl { get; set; }
    public double? ConductorValoracion { get; set; }

    public double PrecioPlaza { get; set; }
    public EnumMoneda Moneda { get; set; }
    public int PlazasDisponibles { get; set; }
    public int Plazas { get; set; } = 1;
}

/// <summary>Pantalla de pago. El Modo decide qué se muestra según el estado de la reserva y del pago.</summary>
public enum ModoPantallaPago
{
    EnEspera,      // Reserva pendiente: el conductor aún no ha respondido
    NoDisponible,  // Rechazada o cancelada: no se cobra nada
    PendientePago, // Aceptada y sin pagar: se muestra el formulario
    Confirmada,    // Aceptada y pago completado
    Reembolsada,   // Pago reembolsado
    ReembolsoSolicitado // El pasajero pidió el reembolso y el conductor aún no ha decidido
}

public sealed class PagarViewModel
{
    public int ReservaId { get; set; }
    public int ViajeId { get; set; }
    public ModoPantallaPago Modo { get; set; }

    public DateTime FechaHoraSalida { get; set; }
    public string OrigenCiudad { get; set; } = string.Empty;
    public string DestinoCiudad { get; set; } = string.Empty;
    public string ConductorNombre { get; set; } = string.Empty;
    public string? ConductorAvatarUrl { get; set; }
    public double? ConductorValoracion { get; set; }

    public int Plazas { get; set; }
    public double Importe { get; set; }
    public EnumMoneda Moneda { get; set; }
    public string? IdTransaccion { get; set; }

    /// <summary>Id del pago (null si todavía no existe). Lo usa el botón "Solicitar reembolso".</summary>
    public int? PagoId { get; set; }
}

/// <summary>Utilidades compartidas por los controladores de las pantallas móviles.</summary>
public static class PantallasMovilHelper
{
    /// <summary>Conductor, o pasajero con la reserva aceptada. Es quien puede leer y escribir en el chat del viaje.</summary>
    public static bool EsParticipanteChat(Viaje viaje, int usuarioId) =>
        (viaje.Conductor is not null && viaje.Conductor.Id == usuarioId)
        || (viaje.Reservas?.Any(r => r.Pasajero is not null
                                  && r.Pasajero.Id == usuarioId
                                  && r.Estado == EstadoReserva.Aceptada) ?? false);

    /// <summary>Un chat solo tiene sentido si hay al menos un pasajero aceptado.</summary>
    public static bool TienePasajerosAceptados(Viaje viaje) =>
        viaje.Reservas?.Any(r => r.Estado == EstadoReserva.Aceptada) ?? false;

    public static string Titulo(Viaje viaje) =>
        $"{viaje.Origen?.Ciudad} → {viaje.Destino?.Ciudad}";

    /// <summary>URL pública del avatar, o null si el usuario no tiene foto.</summary>
    public static string? AvatarUrl(Usuario? usuario)
    {
        if (usuario is null) return null;

        if (!string.IsNullOrWhiteSpace(usuario.Foto) && usuario.Foto.StartsWith('/'))
            return usuario.Foto;

        var carpeta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "usuarios");
        if (!Directory.Exists(carpeta)) return null;

        var archivo = Directory.GetFiles(carpeta, $"usuario_{usuario.Id}.*").FirstOrDefault();
        return archivo is null ? null : $"/uploads/usuarios/{Path.GetFileName(archivo)}";
    }

    /// <summary>Media de reseñas visibles (no rechazadas ni ocultas) escritas por otros sobre viajes de este conductor.</summary>
    public static double? ValoracionConductor(IEnumerable<Resena> resenas, int conductorId)
    {
        var puntuaciones = resenas
            .Where(r => r.Viaje?.Conductor?.Id == conductorId
                     && r.Autor?.Id != conductorId
                     && r.Estado != EstadoResena.Rechazada
                     && r.Estado != EstadoResena.Oculta)
            .Select(r => (double)r.Puntuacion)
            .ToList();

        return puntuaciones.Count == 0 ? null : puntuaciones.Average();
    }
}

/// <summary>Modelo del parcial _CargoAvatar.</summary>
public sealed record CargoAvatarModel(string? Url, int Size = 48);
