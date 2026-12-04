// HARIA-WEB MVC managed manual-controller
/*PROTECTED REGION ID(UsuarioController_manual_usings) ENABLED START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Authorization;
using CarGo.Domain.Entities;
using CarGo.Application.Services;
using CarGo.Application.Exceptions;
using CarGo.Web.Assemblers;
using CarGo.Web.Utils.Security;

using CarGo.Domain.Enums;
using CarGo.Domain.ValueObjects;
/*PROTECTED REGION END*/

namespace CarGo.Web.Controllers;

// Class-level authorization applies to both partial files.
// [Authorize(Roles = "Admin")]
/*PROTECTED REGION ID(UsuarioController_manual_class_attributes) ENABLED START*/
// Class-level authorization applies to both partial files.
// [Authorize(Roles = "Admin")]
/*PROTECTED REGION END*/
public partial class UsuarioController
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(UsuarioController_VerificarDni_POST_attributes) ENABLED START*/
    [Authorize]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> VerificarDni(int p_oid, string p_dni)
    {
    /*PROTECTED REGION ID(UsuarioController_VerificarDni_POST_body) ENABLED START*/

        // El usuario solo puede verificar SU propio DNI: el id sale de la cookie, no del formulario
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Forbid();

        try
        {
            await _usuarioService.VerificarDniAsync(usuarioId, p_dni);
            TempData["Exito"] = "DNI registrado. Queda pendiente de revisión.";
        }
        catch (ModelException error)
        {
            TempData["Error"] = error.Message;
        }
        return RedirectToAction(nameof(Details), new { id = usuarioId });
    /*PROTECTED REGION END*/
    }

    // Buscador y filtro de administración de usuarios (solo admin). Reutiliza la vista Index.
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Buscar(string? email, string? dni, string? filtro)
    {
        var emailBuscado = email?.Trim();
        var dniBuscado = dni?.Trim().ToUpperInvariant();

        IEnumerable<Usuario> resultado;
        if (!string.IsNullOrEmpty(emailBuscado))
        {
            resultado = await _usuarioService.ReadFilterByEmailAsync(emailBuscado);
            if (!string.IsNullOrEmpty(dniBuscado))
            {
                resultado = resultado.Where(u => string.Equals(u.Dni, dniBuscado, StringComparison.OrdinalIgnoreCase));
            }
        }
        else if (!string.IsNullOrEmpty(dniBuscado))
        {
            resultado = await _usuarioService.ReadFilterByDniAsync(dniBuscado);
        }
        else
        {
            resultado = await _usuarioService.ReadAllAsync();
        }

        if (string.Equals(filtro, "bloqueados", StringComparison.OrdinalIgnoreCase))
        {
            resultado = resultado.Where(u => u.EstadoVerificacion == EstadoVerificacion.Rechazado);
        }
        else if (string.Equals(filtro, "dnis", StringComparison.OrdinalIgnoreCase))
        {
            resultado = resultado.Where(u => u.EstadoVerificacion == EstadoVerificacion.Pendiente);
        }

        ViewData["Email"] = emailBuscado;
        ViewData["Dni"] = dniBuscado;
        ViewData["FiltroActivo"] = filtro ?? "todos";
        return View("Index", resultado.Select(UsuarioAssembler.ToViewModel).ToList());
    }

    // Acción rápida de Admin: aprobar DNI, bloquear (Rechazado) o reactivar usuario
    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> CambiarEstadoVerificacion(int id, EstadoVerificacion nuevoEstado, string? filtro)
    {
        var stored = await _usuarioService.ReadOIDAsync(id);
        if (stored is null) return NotFound();

        if (stored.EsAdmin && nuevoEstado == EstadoVerificacion.Rechazado)
        {
            TempData["Error"] = "No puedes bloquear a una cuenta administradora.";
            return RedirectToAction(nameof(Buscar), new { filtro });
        }

        try
        {
            await _usuarioService.ModifyAsync(
                id,
                stored.NombreCompleto,
                stored.Email,
                stored.Password,
                stored.EsAdmin,
                nuevoEstado,
                stored.Foto ?? string.Empty);

            TempData["Exito"] = nuevoEstado switch
            {
                EstadoVerificacion.Verificado => $"Usuario {stored.NombreCompleto} verificado correctamente.",
                EstadoVerificacion.Rechazado => $"Usuario {stored.NombreCompleto} bloqueado / rechazado.",
                _ => $"Estado de {stored.NombreCompleto} actualizado a Pendiente."
            };
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _logger.LogError(ex, "Error al cambiar el estado de verificación del usuario {Id}", id);
            TempData["Error"] = "No se ha podido actualizar el estado del usuario.";
        }

        return RedirectToAction(nameof(Buscar), new { filtro });
    }

    // Subida de foto de perfil del usuario autenticado (o de cualquier usuario si es Admin)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ActualizarFoto(int id, CarGo.Web.ViewModels.UsuarioViewModel model)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioSesionId))
            return Forbid();

        if (!User.IsInRole("Admin") && usuarioSesionId != id)
            return Forbid();

        var foto = model.Foto;

        if (foto == null || foto.Length == 0)
        {
            TempData["Error"] = "Selecciona una imagen válida.";
            return RedirectToAction(nameof(Details), new { id });
        }

        if (foto.Length > 5 * 1024 * 1024)
        {
            TempData["Error"] = "La imagen no puede superar los 5 MB.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var extensionesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extension = Path.GetExtension(foto.FileName).ToLowerInvariant();

        if (!extensionesPermitidas.Contains(extension))
        {
            TempData["Error"] = "Formato no permitido. Usa JPG, PNG o WEBP.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var usuario = await _usuarioService.ReadOIDAsync(id);

        if (usuario == null)
            return NotFound();

        var carpeta = Path.Combine(
            Directory.GetCurrentDirectory(),
            "wwwroot",
            "uploads",
            "usuarios"
        );

        Directory.CreateDirectory(carpeta);

        foreach (var antiguo in Directory.GetFiles(carpeta, $"usuario_{id}.*"))
        {
            System.IO.File.Delete(antiguo);
        }

        var nombreArchivo = $"usuario_{id}{extension}";
        var rutaFisica = Path.Combine(carpeta, nombreArchivo);
        var rutaGuardada = $"/uploads/usuarios/{nombreArchivo}";

        await using (var stream = new FileStream(rutaFisica, FileMode.Create))
        {
            await foto.CopyToAsync(stream);
        }

        try
        {
            await _usuarioService.ActualizarFotoAsync(id, rutaGuardada);
            TempData["Exito"] = "Foto de perfil actualizada correctamente.";
        }
        catch (Exception ex)
        {
            System.IO.File.Delete(rutaFisica);
            _logger.LogError(ex, "Error al actualizar la foto del usuario {Id}", id);
            TempData["Error"] = "No se ha podido actualizar la fotografía.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}