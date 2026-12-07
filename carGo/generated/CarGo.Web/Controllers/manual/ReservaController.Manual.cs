// HARIA-WEB MVC managed manual-controller
/*PROTECTED REGION ID(ReservaController_manual_usings) ENABLED START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CarGo.Domain.Entities;
using CarGo.Application.Services;
using CarGo.Application.UseCases.Reserva;
using CarGo.Web.Assemblers;

using CarGo.Domain.Enums;
using CarGo.Domain.ValueObjects;
using CarGo.Application.Exceptions;
/*PROTECTED REGION END*/

namespace CarGo.Web.Controllers;

// Class-level authorization applies to both partial files.
// [Authorize(Roles = "Admin")]
/*PROTECTED REGION ID(ReservaController_manual_class_attributes) ENABLED START*/
// Class-level authorization applies to both partial files.
// [Authorize(Roles = "Admin")]
/*PROTECTED REGION END*/
public partial class ReservaController
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(ReservaController_AceptarPasajero_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> AceptarPasajero(int p_oid, int p_conductor_oid)
    {
    /*PROTECTED REGION ID(ReservaController_AceptarPasajero_POST_body) ENABLED START*/

        if (!int.TryParse(User.Identity?.Name, out var conductorId))
        {
            return Challenge();
        }

        try
        {
            await _reservaService.AceptarPasajeroAsync(p_oid, conductorId);
            TempData["Exito"] = "Reserva aceptada correctamente.";
        }
        catch (ModelException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al aceptar la reserva {ReservaId}.", p_oid);
            TempData["Error"] = "No se ha podido aceptar la reserva.";
        }

        return RedirectToAction(nameof(Gestionar));
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(ReservaController_RechazarPasajero_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> RechazarPasajero(int p_oid, int p_conductor_oid)
    {
    /*PROTECTED REGION ID(ReservaController_RechazarPasajero_POST_body) ENABLED START*/

        if (!int.TryParse(User.Identity?.Name, out var conductorId))
        {
            return Challenge();
        }

        try
        {
            await _reservaService.RechazarPasajeroAsync(p_oid, conductorId);
            TempData["Exito"] = "Reserva rechazada.";
        }
        catch (ModelException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al rechazar la reserva {ReservaId}.", p_oid);
            TempData["Error"] = "No se ha podido rechazar la reserva.";
        }

        return RedirectToAction(nameof(Gestionar));
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(ReservaController_CancelarReserva_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> CancelarReserva(int p_oid, int p_usuario_oid)
    {
    /*PROTECTED REGION ID(ReservaController_CancelarReserva_POST_body) ENABLED START*/

        if (!int.TryParse(User.Identity?.Name, out var usuarioId))
        {
            return Challenge();
        }

        try
        {
            await _reservaUseCase.CancelarReservaAsync(p_oid, usuarioId);
            TempData["Exito"] = "Reserva cancelada.";
        }
        catch (ModelException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cancelar la reserva {ReservaId}.", p_oid);
            TempData["Error"] = "No se ha podido cancelar la reserva.";
        }

        return RedirectToAction(nameof(Gestionar));
    /*PROTECTED REGION END*/
    }


    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(ReservaController_SolicitarReserva_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> SolicitarReserva(int viajeId, int numPlazas)
    {
        /*PROTECTED REGION ID(ReservaController_SolicitarReserva_POST_body) ENABLED START*/

        // Obtener automáticamente el pasajero autenticado.
        if (!int.TryParse(User.Identity?.Name, out var pasajeroId))
        {
            return Challenge();
        }

        try
        {
            await _reservaService.SolicitarReservaAsync(
                viajeId,
                pasajeroId,
                numPlazas);

            // Claves "Exito"/"Error": son las que muestra el layout (_Mensajes.cshtml) en Reserva/Gestionar
            TempData["Exito"] = "Solicitud de reserva enviada correctamente. El conductor tiene que aceptarla.";
        }
        catch (ModelException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Error al solicitar una reserva para el viaje {ViajeId}.",
                viajeId);

            TempData["Error"] = "No se ha podido enviar la solicitud de reserva.";
        }

        return RedirectToAction("Gestionar", new { mias = true }); // para que tras solicitar la reserva, el pasajero vea el estado de su solicitud

        /*PROTECTED REGION END*/
    }

    /// <summary>True si el usuario es el pasajero, el conductor del viaje o un administrador.</summary>
    private bool EsParteDeLaReserva(Reserva reserva, int usuarioId) =>
        User.IsInRole("Admin")
        || reserva.Pasajero?.Id == usuarioId
        || reserva.Viaje?.Conductor?.Id == usuarioId;
}