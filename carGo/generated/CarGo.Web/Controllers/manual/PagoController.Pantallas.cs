using Microsoft.AspNetCore.Mvc;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;
using CarGo.Domain.ValueObjects;
using CarGo.Application.Exceptions;
using CarGo.Web.ViewModels;

namespace CarGo.Web.Controllers;

// Pantalla móvil de pago. Flujo: solicitud → conductor acepta → el pasajero paga y la reserva queda confirmada.
// Archivo nuevo: HARIA no lo regenera.
public partial class PagoController
{
    /// <summary>Muestra la pantalla que corresponda al estado de la reserva y de su pago.</summary>
    [HttpGet]
    public async Task<IActionResult> Pagar(int reservaId)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var reserva = await unitOfWork.ReservaRepository.ReadAsync(reservaId);
        if (reserva is null) return NotFound();

        if (reserva.Pasajero?.Id != usuarioId && !User.IsInRole("Admin")) return Forbid();

        var viaje = reserva.Viaje ?? throw new ModelException("La reserva no tiene un viaje asociado.");
        var pago = reserva.Pago;

        // El importe lo calcula siempre el servidor: nunca viaja desde el formulario
        var importe = pago?.Monto?.Cantidad ?? (viaje.Precio?.Cantidad ?? 0) * reserva.NumPlazasReservadas;

        var modo = reserva.Estado switch
        {
            EstadoReserva.Pendiente => ModoPantallaPago.EnEspera,
            EstadoReserva.Aceptada when pago?.Estado == EstadoPago.Completado => ModoPantallaPago.Confirmada,
            EstadoReserva.Aceptada when pago?.Estado == EstadoPago.Reembolsado => ModoPantallaPago.Reembolsada,
            EstadoReserva.Aceptada when pago?.Estado == EstadoPago.ReembolsoSolicitado => ModoPantallaPago.ReembolsoSolicitado,
            // Viaje gratuito: aceptada y sin nada que cobrar, la reserva ya está confirmada
            EstadoReserva.Aceptada when pago is null && importe <= 0 => ModoPantallaPago.Confirmada,
            EstadoReserva.Aceptada => ModoPantallaPago.PendientePago,
            _ => ModoPantallaPago.NoDisponible
        };

        // Un pago reembolsado puede pertenecer a una reserva que ya no está aceptada
        if (pago?.Estado == EstadoPago.Reembolsado) modo = ModoPantallaPago.Reembolsada;
        // Igual con un reembolso pedido al cancelar: se muestra que está esperando al conductor
        if (pago?.Estado == EstadoPago.ReembolsoSolicitado) modo = ModoPantallaPago.ReembolsoSolicitado;

        var resenas = await unitOfWork.ResenaRepository.ReadAllAsync();

        return View(new PagarViewModel
        {
            ReservaId = reserva.Id,
            ViajeId = viaje.Id,
            Modo = modo,
            FechaHoraSalida = viaje.FechaHoraSalida,
            OrigenCiudad = viaje.Origen.Ciudad,
            DestinoCiudad = viaje.Destino.Ciudad,
            ConductorNombre = viaje.Conductor?.NombreCompleto ?? string.Empty,
            ConductorAvatarUrl = PantallasMovilHelper.AvatarUrl(viaje.Conductor),
            ConductorValoracion = viaje.Conductor is null ? null : PantallasMovilHelper.ValoracionConductor(resenas, viaje.Conductor.Id),
            Plazas = reserva.NumPlazasReservadas,
            Importe = importe,
            Moneda = pago?.Monto?.Moneda ?? viaje.Precio?.Moneda ?? EnumMoneda.EUR,
            IdTransaccion = pago?.IdTransaccionPasarela,
            PagoId = pago?.Id
        });
    }

    /// <summary>Genera el pago pendiente si no existe y lo completa con la pasarela simulada.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmarPago(int reservaId)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        int pagoId;
        try
        {
            await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();
            var reserva = await unitOfWork.ReservaRepository.ReadAsync(reservaId);
            if (reserva is null) return NotFound();

            if (reserva.Pasajero?.Id != usuarioId && !User.IsInRole("Admin")) return Forbid();

            if (reserva.Estado != EstadoReserva.Aceptada)
            {
                TempData["Error"] = "Solo se pueden pagar reservas aceptadas por el conductor.";
                return RedirectToAction(nameof(Pagar), new { reservaId });
            }

            // Evita cobros duplicados si se pulsa dos veces o se recarga la página
            if (reserva.Pago is { Estado: EstadoPago.Completado or EstadoPago.ReembolsoSolicitado })
            {
                return RedirectToAction(nameof(Pagar), new { reservaId });
            }

            if (reserva.Pago is { Estado: EstadoPago.Reembolsado })
            {
                TempData["Error"] = "El pago de esta reserva ya se reembolsó y no se puede volver a cobrar.";
                return RedirectToAction(nameof(Pagar), new { reservaId });
            }

            var pago = await AsegurarPagoPendienteAsync(unitOfWork, reserva, "MVC.Pago.CrearDesdePantallaPagar");
            pagoId = pago.Id;
        }
        catch (ModelException ex)
        {
            TempData["Error"] = ex.Message;
            return RedirectToAction(nameof(Pagar), new { reservaId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al preparar el pago de la reserva {ReservaId}.", reservaId);
            TempData["Error"] = "No se ha podido preparar el pago.";
            return RedirectToAction(nameof(Pagar), new { reservaId });
        }

        // Reutiliza la acción RealizarPago (comprueba permisos y usa la pasarela simulada).
        // Deja el aviso en TempData["Exito"] o TempData["Error"]; ignoramos su redirección.
        await RealizarPago(pagoId);

        return RedirectToAction(nameof(Pagar), new { reservaId });
    }
}
