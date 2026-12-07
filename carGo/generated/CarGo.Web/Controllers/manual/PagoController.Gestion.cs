using Microsoft.AspNetCore.Mvc;
using CarGo.Web.Assemblers;

namespace CarGo.Web.Controllers;

// Acciones propias (pantalla de gestión de pagos). Archivo nuevo: HARIA no lo regenera.
public partial class PagoController
{
    /// <summary>
    /// Lista de pagos. Un administrador ve todos; el resto solo ve los pagos de sus reservas
    /// (como pasajero) y los de los viajes que conduce.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Gestionar()
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        var visibles = (await _pagoService.ReadAllAsync())
            .Where(p => PuedeVer(p, usuarioId))
            .ToList();

        // Qué botones puede usar este usuario en cada fila
        ViewData["PagosQuePuedePagar"] = visibles.Where(p => PuedePagar(p, usuarioId)).Select(p => p.Id).ToHashSet();
        ViewData["PagosQuePuedeReembolsar"] = visibles.Where(p => PuedeReembolsar(p, usuarioId)).Select(p => p.Id).ToHashSet();
        // Solicitar un reembolso es cosa del pasajero; rechazarlo, del conductor (ni siquiera un Admin)
        ViewData["PagosDondeSoyPasajero"] = visibles.Where(p => p.Reserva?.Pasajero?.Id == usuarioId).Select(p => p.Id).ToHashSet();
        ViewData["PagosDondeSoyConductor"] = visibles.Where(p => p.Reserva?.Viaje?.Conductor?.Id == usuarioId).Select(p => p.Id).ToHashSet();

        var pagos = visibles
            .Select(PagoAssembler.ToViewModel)
            .OrderByDescending(p => p.FechaPago)
            .ToList();

        return View(pagos);
    }
}
