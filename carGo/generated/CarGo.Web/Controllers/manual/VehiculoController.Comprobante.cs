using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using CarGo.Application.Exceptions;
using CarGo.Application.Services;
using CarGo.Domain.Enums;
using CarGo.Web.Assemblers;

namespace CarGo.Web.Controllers;

// Comprobante de matrícula: el dueño sube el permiso de circulación (o la ficha técnica)
// y un administrador lo revisa. Los documentos se guardan FUERA de wwwroot
// (App_Data/comprobantes) para que nadie pueda abrirlos con un enlace directo:
// solo se sirven a través de VerComprobante, al dueño y a los administradores.
public partial class VehiculoController
{
    private const long MaxBytesComprobante = 8 * 1024 * 1024;
    private static readonly string[] ExtensionesComprobante = { ".pdf", ".jpg", ".jpeg", ".png" };

    private string CarpetaComprobantes()
    {
        var env = HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
        var carpeta = Path.Combine(env.ContentRootPath, "App_Data", "comprobantes");
        Directory.CreateDirectory(carpeta);
        return carpeta;
    }

    // Avisa si otra persona ya tiene registrado un coche con la misma matrícula
    private async Task ComprobarMatriculaRepetidaAsync(VehiculoService service, string? matricula, int? excluirId)
    {
        var normalizada = VehiculoService.NormalizarMatricula(matricula);
        if (normalizada.Length == 0) return;

        var repetida = (await service.ReadAllAsync())
            .Any(v => v.Id != excluirId && VehiculoService.NormalizarMatricula(v.Matricula) == normalizada);
        if (repetida)
            ModelState.AddModelError(nameof(CarGo.Web.ViewModels.VehiculoViewModel.Matricula), "Ya hay un vehículo registrado con esta matrícula.");
    }

    // ---------- El dueño sube el comprobante ----------
    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequestSizeLimit(10 * 1024 * 1024)]
    public async Task<IActionResult> SubirComprobante(int id, IFormFile? comprobante)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Forbid();

        var vehiculo = await _vehiculoService.ReadOIDAsync(id);
        if (vehiculo == null) return NotFound();
        if (!User.IsInRole("Admin") && vehiculo.Propietario?.Id != usuarioId) return Forbid();

        var error = ValidarArchivoComprobante(comprobante, out var extension);
        if (error != null)
        {
            TempData["ErrorMessage"] = error;
            return RedirectToAction(nameof(Details), null, new { id }, "comprobante");
        }

        var carpeta = CarpetaComprobantes();
        var nombre = $"vehiculo_{id}_{DateTime.UtcNow:yyyyMMddHHmmss}{extension}";
        var ruta = Path.Combine(carpeta, nombre);
        var anterior = vehiculo.ComprobanteMatricula;

        try
        {
            await using (var stream = new FileStream(ruta, FileMode.CreateNew))
            {
                await comprobante!.CopyToAsync(stream);
            }

            await _vehiculoService.SubirComprobanteAsync(id, usuarioId, nombre);

            // El documento anterior ya no se usa (salvo el de ejemplo de los datos iniciales)
            if (!string.IsNullOrWhiteSpace(anterior) && anterior.StartsWith("vehiculo_"))
            {
                var rutaAnterior = Path.Combine(carpeta, Path.GetFileName(anterior));
                if (System.IO.File.Exists(rutaAnterior)) System.IO.File.Delete(rutaAnterior);
            }

            TempData["SuccessMessage"] = "Comprobante enviado. Te avisaremos cuando lo revisemos (normalmente en 24-48 h).";
        }
        catch (ModelException ex)
        {
            if (System.IO.File.Exists(ruta)) System.IO.File.Delete(ruta);
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception ex)
        {
            if (System.IO.File.Exists(ruta)) System.IO.File.Delete(ruta);
            _logger.LogError(ex, "Error al subir el comprobante del vehículo {Id}", id);
            TempData["ErrorMessage"] = "No se ha podido guardar el comprobante. Inténtalo de nuevo.";
        }

        return RedirectToAction(nameof(Details), null, new { id }, "comprobante");
    }

    // Comprueba tamaño, extensión y que el contenido sea de verdad un PDF/JPG/PNG
    private static string? ValidarArchivoComprobante(IFormFile? archivo, out string extension)
    {
        extension = string.Empty;
        if (archivo == null || archivo.Length == 0) return "Elige el archivo del comprobante.";
        if (archivo.Length > MaxBytesComprobante) return "El comprobante no puede superar los 8 MB.";

        extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
        if (!ExtensionesComprobante.Contains(extension)) return "Formato no permitido. Sube un PDF, JPG o PNG.";

        // Primeros bytes del archivo ("firma"): evita que se suba otra cosa renombrada
        var cabecera = new byte[8];
        using (var s = archivo.OpenReadStream())
        {
            var leidos = s.Read(cabecera, 0, cabecera.Length);
            if (leidos < 4) return "El archivo está vacío o dañado.";
        }
        bool esPdf = cabecera[0] == 0x25 && cabecera[1] == 0x50 && cabecera[2] == 0x44 && cabecera[3] == 0x46;          // %PDF
        bool esPng = cabecera[0] == 0x89 && cabecera[1] == 0x50 && cabecera[2] == 0x4E && cabecera[3] == 0x47;          // .PNG
        bool esJpg = cabecera[0] == 0xFF && cabecera[1] == 0xD8 && cabecera[2] == 0xFF;
        bool coincide = extension switch
        {
            ".pdf" => esPdf,
            ".png" => esPng,
            _ => esJpg
        };
        return coincide ? null : "El contenido del archivo no coincide con su formato. Sube un PDF, JPG o PNG válido.";
    }

    // ---------- Ver el documento (solo el dueño y los administradores) ----------
    [HttpGet]
    public async Task<IActionResult> VerComprobante(int id)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Forbid();

        var vehiculo = await _vehiculoService.ReadOIDAsync(id);
        if (vehiculo == null || string.IsNullOrWhiteSpace(vehiculo.ComprobanteMatricula)) return NotFound();
        if (!User.IsInRole("Admin") && vehiculo.Propietario?.Id != usuarioId) return Forbid();

        // GetFileName evita rutas del tipo "../../" guardadas en la base de datos
        var ruta = Path.Combine(CarpetaComprobantes(), Path.GetFileName(vehiculo.ComprobanteMatricula));
        if (!System.IO.File.Exists(ruta)) return NotFound();

        var tipo = Path.GetExtension(ruta).ToLowerInvariant() switch
        {
            ".pdf" => "application/pdf",
            ".png" => "image/png",
            _ => "image/jpeg"
        };
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        Response.Headers["Cache-Control"] = "private, no-store";
        return PhysicalFile(ruta, tipo);
    }

    // ---------- Panel del administrador: comprobantes por revisar ----------
    [HttpGet]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> Comprobantes(string? estado)
    {
        var vehiculos = (await _vehiculoService.ReadAllAsync())
            .Select(VehiculoAssembler.ToViewModelConFicha)
            .Where(v => v.EstadoComprobante != null)
            .ToList();

        var filtro = estado switch
        {
            "verificados" => EstadoVerificacion.Verificado,
            "rechazados" => EstadoVerificacion.Rechazado,
            _ => EstadoVerificacion.Pendiente
        };

        ViewData["Filtro"] = estado is "verificados" or "rechazados" ? estado : "pendientes";
        ViewData["Pendientes"] = vehiculos.Count(v => v.EstadoComprobante == EstadoVerificacion.Pendiente);
        ViewData["Verificados"] = vehiculos.Count(v => v.EstadoComprobante == EstadoVerificacion.Verificado);
        ViewData["Rechazados"] = vehiculos.Count(v => v.EstadoComprobante == EstadoVerificacion.Rechazado);

        return View(vehiculos
            .Where(v => v.EstadoComprobante == filtro)
            .OrderBy(v => v.FechaSubidaComprobante) // el más antiguo primero
            .ToList());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Admin")]
    public async Task<IActionResult> VerificarComprobante(int id, bool aprobado, string? motivo, string? volver)
    {
        if (!int.TryParse(User.Identity?.Name, out var adminId)) return Forbid();

        try
        {
            await _vehiculoService.VerificarComprobanteAsync(id, adminId, aprobado, motivo ?? string.Empty);
            TempData["SuccessMessage"] = aprobado
                ? "Matrícula verificada. Hemos avisado al propietario."
                : "Comprobante rechazado. Hemos avisado al propietario con el motivo.";
        }
        catch (ModelException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return volver == "ficha"
            ? RedirectToAction(nameof(Details), null, new { id }, "comprobante")
            : RedirectToAction(nameof(Comprobantes));
    }
}
