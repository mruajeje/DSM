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
    [Authorize(Roles = "Pasajero")]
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

    // Buscador de usuarios por email y/o DNI (solo admin). Reutiliza la vista Index.
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Buscar(string? email, string? dni)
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

        ViewData["Email"] = emailBuscado;
        ViewData["Dni"] = dniBuscado;
        return View("Index", resultado.Select(UsuarioAssembler.ToViewModel).ToList());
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