// HARIA-WEB MVC managed manual-controller
/*PROTECTED REGION ID(NotificacionController_manual_usings) ENABLED START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CarGo.Domain.Entities;
using CarGo.Application.Services;
using CarGo.Application.Exceptions;
using CarGo.Web.Assemblers;

using CarGo.Domain.Enums;
using CarGo.Domain.ValueObjects;
/*PROTECTED REGION END*/

namespace CarGo.Web.Controllers;

// Class-level authorization applies to both partial files.
// [Authorize(Roles = "Admin")]
/*PROTECTED REGION ID(NotificacionController_manual_class_attributes) ENABLED START*/
// Class-level authorization applies to both partial files.
// [Authorize(Roles = "Admin")]
/*PROTECTED REGION END*/
public partial class NotificacionController
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(NotificacionController_MarcarComoLeida_POST_attributes) ENABLED START*/
    [Authorize]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> MarcarComoLeida(int p_oid, int p_usuario_oid)
    {
    /*PROTECTED REGION ID(NotificacionController_MarcarComoLeida_POST_body) ENABLED START*/

        // Solo se puede marcar como leída una notificación propia
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Forbid();

        try
        {
            await _notificacionService.MarcarComoLeidaAsync(p_oid, usuarioId);
        }
        catch (ModelException error)
        {
            TempData["Error"] = error.Message;
        }
        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> MarcarTodasComoLeidas()
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Forbid();

        var todas = await _notificacionService.ReadAllAsync();
        var pendientes = todas.Where(n => !n.Leida && n.UsuarioNotificado?.Id == usuarioId).ToList();

        foreach (var notif in pendientes)
        {
            try
            {
                await _notificacionService.MarcarComoLeidaAsync(notif.Id, usuarioId);
            }
            catch (ModelException)
            {
                // Ignora notificaciones que ya estuvieran leídas o no pertenezcan al usuario
            }
        }

        if (pendientes.Count > 0)
        {
            TempData["Exito"] = "Todas las notificaciones se han marcado como leídas.";
        }
        return RedirectToAction(nameof(Index));
    }

    // Id del usuario logueado (sale de la cookie)
    private int? UsuarioActualId() => int.TryParse(User.Identity?.Name, out var id) ? id : null;
}