using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;
using CarGo.Application.Services;
using CarGo.Application.Exceptions;

namespace CarGo.Web.Controllers;

public partial class VehiculoController
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> SubirFoto(int id, CarGo.Web.ViewModels.VehiculoViewModel model)
    {
        // El usuario solamente puede cambiar la foto de sus propios vehiculos

        if (!int.TryParse(User.Identity?.Name, out var usuarioSesionId))
            return Forbid();

        var vehiculo = await _vehiculoService.ReadOIDAsync(id);

        if (vehiculo == null)
            return NotFound();

        // El admin puede cambiar las de cualquier vehiculo
        if (!User.IsInRole("Admin") && vehiculo.Propietario?.Id != usuarioSesionId)
            return Forbid();

        if (model.Foto == null || model.Foto.Length == 0)
        {
            TempData["ErrorMessage"] = "Selecciona una imagen válida.";
            return RedirectToAction(nameof(Details), new { id });
        }

        var error = await GuardarFotoAsync(id, model.Foto);
        if (error == null)
            TempData["SuccessMessage"] = "Foto del vehículo actualizada correctamente.";
        else
            TempData["ErrorMessage"] = error;

        return RedirectToAction(nameof(Details), new { id });
    }

    // Marca el coche como principal del usuario (el resto deja de serlo)
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarcarPrincipal(int id)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioSesionId))
            return Forbid();

        var vehiculo = await _vehiculoService.ReadOIDAsync(id);
        if (vehiculo == null)
            return NotFound();

        if (!User.IsInRole("Admin") && vehiculo.Propietario?.Id != usuarioSesionId)
            return Forbid();

        try
        {
            // Se usa el propietario real del coche (también cuando lo hace un Admin)
            await _vehiculoService.MarcarPrincipalAsync(id, vehiculo.Propietario?.Id ?? usuarioSesionId);
            TempData["SuccessMessage"] = $"{vehiculo.MarcaModelo} es ahora tu vehículo principal.";
        }
        catch (ModelException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    // Pasa la ficha del formulario a la operación actualizarFicha.
    // Los campos vacíos se mandan como 0 / fecha mínima, que el servicio guarda como null.
    private static Task GuardarFichaAsync(VehiculoService service, int id, CarGo.Web.ViewModels.VehiculoViewModel model) =>
        service.ActualizarFichaAsync(
            id,
            model.NumPlazas ?? 0,
            model.NumMaletas ?? 0,
            model.AceptaViajesLargos,
            model.AnyoFabricacion ?? 0,
            model.Kilometraje ?? 0,
            model.Color ?? string.Empty,
            model.Combustible ?? string.Empty,
            model.FechaUltimaRevision ?? DateTime.MinValue,
            model.HistorialReparaciones ?? string.Empty);

    // Guarda la foto en wwwroot/uploads/vehiculos y su ruta en el atributo Foto.
    // Devuelve null si todo va bien o el mensaje de error.
    private async Task<string?> GuardarFotoAsync(int id, IFormFile foto)
    {
        // Limitamos el tamano a 5MB
        if (foto.Length > 5 * 1024 * 1024)
            return "La imagen no puede superar los 5 MB.";

        // Se comprueban las extensiones permitidas
        var extensionesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extension = Path.GetExtension(foto.FileName).ToLowerInvariant();
        if (!extensionesPermitidas.Contains(extension))
            return "Formato no permitido. Usa JPG, PNG o WEBP.";

        var carpeta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", "vehiculos");
        Directory.CreateDirectory(carpeta);

        // Si había una foto con otra extensión, se borra para no dejar restos
        foreach (var anterior in Directory.GetFiles(carpeta, $"vehiculo_{id}.*"))
        {
            if (!anterior.EndsWith(extension, StringComparison.OrdinalIgnoreCase))
                System.IO.File.Delete(anterior);
        }

        var nombreArchivo = $"vehiculo_{id}{extension}";
        var rutaFisica = Path.Combine(carpeta, nombreArchivo);
        // ?v= evita que el navegador enseñe la foto antigua guardada en caché
        var rutaGuardada = $"/uploads/vehiculos/{nombreArchivo}?v={DateTime.UtcNow.Ticks}";

        try
        {
            await using (var stream = new FileStream(rutaFisica, FileMode.Create))
            {
                await foto.CopyToAsync(stream);
            }

            // Guardamos su ruta en el atributo Foto de la base de datos
            await _vehiculoService.ActualizarFotoAsync(id, rutaGuardada);
            return null;
        }
        catch (Exception ex)
        {
            if (System.IO.File.Exists(rutaFisica))
                System.IO.File.Delete(rutaFisica);

            _logger.LogError(ex, "Error al actualizar la foto del vehículo {Id}", id);
            return "No se ha podido actualizar la fotografía.";
        }
    }
}
