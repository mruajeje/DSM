using Microsoft.AspNetCore.Mvc;
using CarGo.Domain.Enums;
using CarGo.Web.ViewModels;

namespace CarGo.Web.Controllers;

// Pantalla móvil "Reservar viaje": resumen previo a enviar la solicitud.
// Archivo nuevo: HARIA no lo regenera.
public partial class ReservaController
{
    /// <summary>
    /// Muestra el resumen del viaje y el importe. El botón de la vista envía la solicitud
    /// a la acción ya existente SolicitarReserva (viajeId, numPlazas).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Reservar(int viajeId, int plazas = 1)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var viaje = await unitOfWork.ViajeRepository.ReadAsync(viajeId);
        if (viaje is null) return NotFound();

        string? motivo = null;
        if (viaje.Estado != EstadoViaje.Publicado)
        {
            motivo = "Solo se pueden solicitar reservas en viajes publicados.";
        }
        else if (viaje.Conductor?.Id == usuarioId)
        {
            motivo = "No puedes solicitar una reserva en tu propio viaje.";
        }
        else if (viaje.NumPlazasDisponibles <= 0)
        {
            motivo = "Este viaje ya no tiene plazas disponibles.";
        }
        else
        {
            var previas = await unitOfWork.ReservaRepository.ReadByViajeYPasajeroAsync(viajeId, usuarioId);
            if (previas.Any(r => r.Estado != EstadoReserva.Rechazada))
                motivo = "Ya tienes una solicitud para este viaje. Puedes seguirla desde Reservas > Gestionar.";
        }

        if (motivo is not null)
        {
            TempData["ErrorMessage"] = motivo; // Viaje/Details muestra esta clave
            return RedirectToAction("Details", "Viaje", new { id = viajeId });
        }

        var conductorId = viaje.Conductor!.Id;
        var resenas = await unitOfWork.ResenaRepository.ReadAllAsync();

        return View(new ReservarViewModel
        {
            ViajeId = viajeId,
            FechaHoraSalida = viaje.FechaHoraSalida,
            OrigenCiudad = viaje.Origen.Ciudad,
            OrigenDireccion = viaje.Origen.Direccion,
            DestinoCiudad = viaje.Destino.Ciudad,
            DestinoDireccion = viaje.Destino.Direccion,
            PermiteMascotas = viaje.PermiteMascotas,
            PermiteEquipaje = viaje.PermiteEquipaje,
            Observaciones = viaje.Observaciones,
            ConductorId = conductorId,
            ConductorNombre = viaje.Conductor.NombreCompleto,
            ConductorAvatarUrl = PantallasMovilHelper.AvatarUrl(viaje.Conductor),
            ConductorValoracion = PantallasMovilHelper.ValoracionConductor(resenas, conductorId),
            PrecioPlaza = viaje.Precio?.Cantidad ?? 0,
            Moneda = viaje.Precio?.Moneda ?? EnumMoneda.EUR,
            PlazasDisponibles = viaje.NumPlazasDisponibles,
            Plazas = Math.Clamp(plazas, 1, viaje.NumPlazasDisponibles)
        });
    }
}
