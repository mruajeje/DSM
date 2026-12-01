using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Http;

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

        var foto = model.Foto;

        if (foto == null || foto.Length == 0)
        {
            TempData["ErrorMessage"] = "Selecciona una imagen válida.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Limitamos el tamano a 5MB
        if (foto.Length > 5 * 1024 * 1024)
        {
            TempData["ErrorMessage"] = "La imagen no puede superar los 5 MB.";
            return RedirectToAction(nameof(Details), new { id });
        }


        var extensionesPermitidas = new[] { ".jpg", ".jpeg", ".png", ".webp" };
        var extension = Path.GetExtension(foto.FileName).ToLowerInvariant();

        // Se comprueban las extensiones permitidas
        if (!extensionesPermitidas.Contains(extension))
        {
            TempData["ErrorMessage"] = "Formato no permitido. Usa JPG, PNG o WEBP.";
            return RedirectToAction(nameof(Details), new { id });
        }

        // Guardamos la imagen en wwwroot/uploads/vehiculos
        var carpeta = Path.Combine(
            Directory.GetCurrentDirectory(),
            "wwwroot",
            "uploads",
            "vehiculos"
        );

        Directory.CreateDirectory(carpeta);

        var nombreArchivo = $"vehiculo_{id}{extension}";
        var rutaFisica = Path.Combine(carpeta, nombreArchivo);
        var rutaGuardada = $"/uploads/vehiculos/{nombreArchivo}";

        try
        {
            // Guardamos su ruta en el atributo Foto de la base de datos
            await using (var stream = new FileStream(rutaFisica, FileMode.Create))
            {
                await foto.CopyToAsync(stream);
            }

            await _vehiculoService.ActualizarFotoAsync(id, rutaGuardada);

            TempData["SuccessMessage"] = "Foto del vehículo actualizada correctamente.";
        }
        catch (Exception ex)
        {
            if (System.IO.File.Exists(rutaFisica))
                System.IO.File.Delete(rutaFisica);

            _logger.LogError(ex, "Error al actualizar la foto del vehículo {Id}", id);
            TempData["ErrorMessage"] = "No se ha podido actualizar la fotografía.";
        }

        return RedirectToAction(nameof(Details), new { id });
    }
}