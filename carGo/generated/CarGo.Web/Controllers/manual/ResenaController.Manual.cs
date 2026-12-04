// HARIA-WEB MVC managed manual-controller
/*PROTECTED REGION ID(ResenaController_manual_usings) ENABLED START*/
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
/*PROTECTED REGION ID(ResenaController_manual_class_attributes) ENABLED START*/
// Class-level authorization applies to both partial files.
// [Authorize(Roles = "Admin")]
/*PROTECTED REGION END*/
public partial class ResenaController
{
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Gestionar(string? filtro)
    {
        var todas = (await _resenaService.ReadAllAsync())
            .Select(ResenaAssembler.ToViewModel)
            .OrderByDescending(r => r.FechaCreacion)
            .ToList();

        ViewData["FiltroActivo"] = string.IsNullOrWhiteSpace(filtro) ? "bloqueadas" : filtro.ToLowerInvariant();
        return View(todas);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(ResenaController_ModerarContenido_POST_attributes) ENABLED START*/
    [Authorize(Roles = "Admin")]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> ModerarContenido(int p_oid, int p_admin_oid, EstadoResena p_decision, string p_motivo, string? returnTo = null)
    {
    /*PROTECTED REGION ID(ResenaController_ModerarContenido_POST_body) ENABLED START*/

        // El admin es quien está logueado, no lo que venga del formulario
        if (!int.TryParse(User.Identity?.Name, out var adminId)) return Forbid();

        var motivoFinal = string.IsNullOrWhiteSpace(p_motivo)
            ? (p_decision == EstadoResena.Aceptada ? "Aprobada por administración" : "Bloqueada por incumplir las normas de CarGo")
            : p_motivo.Trim();

        try
        {
            await _resenaService.ModerarContenidoAsync(p_oid, adminId, p_decision, motivoFinal);
            TempData["Exito"] = p_decision == EstadoResena.Aceptada
                ? "Reseña aprobada y publicada correctamente."
                : "Reseña bloqueada / ocultada correctamente.";
        }
        catch (ModelException error)
        {
            TempData["Error"] = error.Message;
        }

        if (string.Equals(returnTo, "Gestionar", StringComparison.OrdinalIgnoreCase))
        {
            return RedirectToAction(nameof(Gestionar));
        }

        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    // Id del usuario logueado (sale de la cookie)
    private int? UsuarioActualId() => int.TryParse(User.Identity?.Name, out var id) ? id : null;

    // Admin, o el autor de la reseña
    private bool EsAdminOAutor(int? autorId) =>
        User.IsInRole("Admin") || (autorId.HasValue && autorId == UsuarioActualId());
}