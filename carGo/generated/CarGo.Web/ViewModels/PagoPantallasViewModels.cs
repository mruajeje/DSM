using CarGo.Domain.Enums;

namespace CarGo.Web.ViewModels;

// Modelos de las pantallas "Mis pagos" y "Buscar pagos". Archivo nuevo: HARIA no lo genera.

/// <summary>Una fila de las listas de pagos (una reserva con su pago, si ya lo tiene).</summary>
public sealed class PagoFila
{
    public int? PagoId { get; set; }
    public int ReservaId { get; set; }
    public string Ruta { get; set; } = string.Empty;
    public string Pasajero { get; set; } = string.Empty;
    public double Importe { get; set; }
    public EnumMoneda Moneda { get; set; } = EnumMoneda.EUR;
    /// <summary>Fecha en que se solicitó la reserva.</summary>
    public DateTime Solicitada { get; set; }
    public DateTime? FechaPago { get; set; }
    public EstadoPago? EstadoPago { get; set; }
    public EstadoReserva EstadoReserva { get; set; }
    /// <summary>El usuario es el pasajero que paga (puede pagar o pedir reembolso).</summary>
    public bool SoyPasajero { get; set; }
    /// <summary>El usuario conduce el viaje (decide los reembolsos).</summary>
    public bool SoyConductor { get; set; }

    public string ImporteTexto =>
        Importe.ToString("0.00", new System.Globalization.CultureInfo("es-ES")) + (Moneda == EnumMoneda.USD ? "$" : "€");
}

/// <summary>Qué columnas y botones lleva una lista de pagos (parcial _TablaPagos).</summary>
public enum TipoListaPagos
{
    /// <summary>Pendientes de pago: Detalles, Pagar y Cancelar.</summary>
    Pendientes,
    /// <summary>Realizados: Detalles.</summary>
    Realizados,
    /// <summary>Reembolsados: Detalles y Eliminar.</summary>
    Reembolsados,
    /// <summary>Cobros en mis viajes (conductor): Ver y aprobar o rechazar reembolsos.</summary>
    Cobros,
    /// <summary>Resultados de la búsqueda.</summary>
    Busqueda
}

public sealed class PagoTablaModel
{
    public TipoListaPagos Tipo { get; set; }
    public List<PagoFila> Filas { get; set; } = new();
    public string Vacio { get; set; } = "No hay pagos.";
    /// <summary>Dirección a la que se vuelve después de pulsar un botón (la pantalla actual).</summary>
    public string Volver { get; set; } = "/Pago/Gestionar";
}

/// <summary>Pantalla "Mis pagos".</summary>
public sealed class MisPagosViewModel
{
    public PagoTablaModel Pendientes { get; set; } = new();
    public PagoTablaModel Realizados { get; set; } = new();
    public PagoTablaModel Reembolsados { get; set; } = new();
    public PagoTablaModel Cobros { get; set; } = new();
    /// <summary>Solo para administradores: pagos en los que no participan.</summary>
    public PagoTablaModel? Otros { get; set; }
}

/// <summary>Pantalla "Buscar pagos".</summary>
public sealed class PagoBuscarViewModel
{
    public EstadoPago? Estado { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
    public bool Buscado { get; set; }
    public PagoTablaModel Resultados { get; set; } = new();
}

/// <summary>Texto y color de las píldoras de estado del pago (iguales en todas las pantallas).</summary>
public static class PildoraPago
{
    /// <summary>
    /// Sin pago todavía: "Pendiente" mientras la reserva sigue viva; en rechazadas o canceladas, null.
    /// </summary>
    public static (string Texto, string Clase)? De(EstadoPago? pago, EstadoReserva reserva) => pago switch
    {
        EstadoPago.Pendiente => ("Pendiente", "cr-estado--pendiente"),
        EstadoPago.Completado => ("Pagado", "cr-estado--ok"),
        EstadoPago.ReembolsoSolicitado => ("Reembolso solicitado", "cr-estado--plum"),
        EstadoPago.Reembolsado => ("Reembolsado", "cr-estado--azul"),
        null when reserva is EstadoReserva.Pendiente or EstadoReserva.Aceptada => ("Pendiente", "cr-estado--pendiente"),
        _ => null
    };
}
