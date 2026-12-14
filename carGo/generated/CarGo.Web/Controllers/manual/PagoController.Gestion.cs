using Microsoft.AspNetCore.Mvc;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;
using CarGo.Web.ViewModels;

namespace CarGo.Web.Controllers;

// Pantallas "Mis pagos", "Buscar pagos" y detalle del pago. Archivo nuevo: HARIA no lo regenera.
public partial class PagoController
{
    /// <summary>
    /// "Mis pagos" (mockup "Mis Pagos"):
    ///  - Pendientes de pago: mis reservas pendientes o aceptadas que aún no he pagado.
    ///  - Realizados: lo que he pagado (también si he pedido el reembolso).
    ///  - Reembolsados: lo que me han devuelto (se puede eliminar de la lista).
    ///  - Cobros en mis viajes: lo que me pagan los pasajeros de los viajes que conduzco.
    ///  - Resto (solo Admin): pagos en los que no participa.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Gestionar()
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();
        var esAdmin = User.IsInRole("Admin");
        var volver = Url.Action(nameof(Gestionar)) ?? "/Pago/Gestionar";

        // Unidad de trabajo propia: así se recorren reserva, viaje y pasajero con la sesión abierta
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var reservas = await unitOfWork.ReservaRepository.ReadAllAsync();
        var pagos = await unitOfWork.PagoRepository.ReadAllAsync();

        // Pendientes: se parte de las reservas, porque una reserva pendiente aún no tiene pago
        var pendientes = reservas
            .Where(r => r.Pasajero?.Id == usuarioId
                        && (r.Estado == EstadoReserva.Pendiente || r.Estado == EstadoReserva.Aceptada)
                        && (r.Pago is null || r.Pago.Estado == EstadoPago.Pendiente))
            .Select(r => CrearFila(r, usuarioId))
            .OrderByDescending(f => f.Solicitada)
            .ToList();

        var misPagos = pagos.Where(p => p.Reserva?.Pasajero?.Id == usuarioId).ToList();

        var modelo = new MisPagosViewModel
        {
            Pendientes = new PagoTablaModel
            {
                Tipo = TipoListaPagos.Pendientes,
                Filas = pendientes,
                Vacio = "No tienes nada pendiente de pago.",
                Volver = volver
            },
            Realizados = new PagoTablaModel
            {
                Tipo = TipoListaPagos.Realizados,
                Filas = Filas(misPagos.Where(p => p.Estado is EstadoPago.Completado or EstadoPago.ReembolsoSolicitado), usuarioId),
                Vacio = "Aún no has realizado ningún pago.",
                Volver = volver
            },
            Reembolsados = new PagoTablaModel
            {
                Tipo = TipoListaPagos.Reembolsados,
                Filas = Filas(misPagos.Where(p => p.Estado == EstadoPago.Reembolsado), usuarioId),
                Vacio = "No te han devuelto ningún pago.",
                Volver = volver
            },
            Cobros = new PagoTablaModel
            {
                Tipo = TipoListaPagos.Cobros,
                Filas = Filas(pagos.Where(p => p.Reserva?.Viaje?.Conductor?.Id == usuarioId), usuarioId),
                Vacio = "Todavía no hay pagos en tus viajes.",
                Volver = volver
            }
        };

        if (esAdmin)
        {
            var otros = pagos.Where(p => p.Reserva?.Pasajero?.Id != usuarioId && p.Reserva?.Viaje?.Conductor?.Id != usuarioId);
            modelo.Otros = new PagoTablaModel
            {
                Tipo = TipoListaPagos.Busqueda,
                Filas = Filas(otros, usuarioId),
                Vacio = "",
                Volver = volver
            };
        }

        return View(modelo);
    }

    /// <summary>
    /// "Buscar pagos": filtra los pagos que puede ver el usuario por estado y por fecha del pago.
    /// Sin estado se buscan todos; sin fechas, el último mes.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Buscar(EstadoPago? estado, DateTime? desde, DateTime? hasta)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        var modelo = new PagoBuscarViewModel { Estado = estado, Desde = desde, Hasta = hasta };

        // Primera visita (sin nada en la URL): solo el formulario
        if (!Request.Query.Any())
        {
            return View(modelo);
        }

        var inicio = (desde ?? DateTime.Today.AddMonths(-1)).Date;
        var fin = (hasta ?? DateTime.Today).Date.AddDays(1);   // "hasta" incluido
        if (inicio >= fin)
        {
            ModelState.AddModelError(string.Empty, "La fecha «desde» no puede ser posterior a «hasta».");
            return View(modelo);
        }

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var pagos = (await unitOfWork.PagoRepository.ReadAllAsync())
            .Where(p => PuedeVer(p, usuarioId))
            .Where(p => estado is null || p.Estado == estado)
            .Where(p => p.FechaPago >= inicio && p.FechaPago < fin)
            .OrderByDescending(p => p.FechaPago);

        modelo.Buscado = true;
        modelo.Resultados = new PagoTablaModel
        {
            Tipo = TipoListaPagos.Busqueda,
            Filas = Filas(pagos, usuarioId),
            Vacio = "No hay pagos con esos criterios.",
            // Tras pulsar un botón en los resultados se vuelve a esta misma búsqueda
            Volver = Request.PathBase + Request.Path + Request.QueryString
        };
        return View(modelo);
    }

    /// <summary>
    /// Detalle del pago (mockups "Detalles de Pagos Realizados" y "Reembolsados"). Usa la misma
    /// pantalla que el detalle de la reserva, con los datos del pago. La acción Details la llama.
    /// </summary>
    private async Task<IActionResult> MostrarDetallePagoAsync(int id)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var pago = await unitOfWork.PagoRepository.ReadAsync(id);
        if (pago is null || pago.Reserva is null) return NotFound();
        // Solo lo ve el pasajero, el conductor del viaje o un administrador
        if (!PuedeVer(pago, usuarioId)) return Forbid();

        var modelo = await ReservaDetalleFactory.CrearAsync(unitOfWork, pago.Reserva, usuarioId);
        modelo.VistaPago = true;
        modelo.VolverUrl = Url.Action(nameof(Gestionar)) ?? "/Pago/Gestionar";
        return View("~/Views/Reserva/Detalle.cshtml", modelo);
    }

    // ───────────── Métodos auxiliares ─────────────

    private static List<PagoFila> Filas(IEnumerable<Pago> pagos, int usuarioId) =>
        pagos.Where(p => p.Reserva is not null)
             .Select(p => CrearFila(p.Reserva, usuarioId))
             .ToList();

    private static PagoFila CrearFila(Reserva reserva, int usuarioId)
    {
        var viaje = reserva.Viaje;
        var pago = reserva.Pago;
        return new PagoFila
        {
            PagoId = pago?.Id,
            ReservaId = reserva.Id,
            Ruta = $"{viaje?.Origen?.Ciudad} - {viaje?.Destino?.Ciudad}",
            Pasajero = reserva.Pasajero?.NombreCompleto ?? string.Empty,
            // Si ya hay pago se usa su importe; si no, precio por plaza x plazas
            Importe = pago?.Monto?.Cantidad ?? (viaje?.Precio?.Cantidad ?? 0) * reserva.NumPlazasReservadas,
            Moneda = pago?.Monto?.Moneda ?? viaje?.Precio?.Moneda ?? EnumMoneda.EUR,
            Solicitada = reserva.FechaSolicitud,
            FechaPago = pago?.FechaPago,
            EstadoPago = pago?.Estado,
            EstadoReserva = reserva.Estado,
            SoyPasajero = reserva.Pasajero?.Id == usuarioId,
            SoyConductor = viaje?.Conductor?.Id == usuarioId
        };
    }
}
