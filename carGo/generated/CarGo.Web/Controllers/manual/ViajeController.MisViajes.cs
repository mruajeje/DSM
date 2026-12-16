using Microsoft.AspNetCore.Mvc;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;
using CarGo.Web.ViewModels;

namespace CarGo.Web.Controllers;

// Pantallas "Mis viajes" (pendientes / realizados) y "Vista previa" de un viaje pendiente.
public partial class ViajeController
{
    // Reúne los viajes del usuario: los que conduce y los que tiene reservados.
    private async Task<MisViajesViewModel> CargarMisViajesAsync(int usuarioId)
    {
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var reservas = await unitOfWork.ReservaRepository.ReadAllAsync();
        var viajes = await unitOfWork.ViajeRepository.ReadAllAsync();
        var pagos = await unitOfWork.PagoRepository.ReadAllAsync();

        // Estado del pago de cada reserva (si lo tiene)
        var pagoPorReserva = pagos
            .Where(p => p.Reserva != null)
            .GroupBy(p => p.Reserva.Id)
            .ToDictionary(g => g.Key, g => g.Last().Estado);

        var items = new List<MiViajeItemViewModel>();

        // 1. Viajes en los que voy de pasajero (sin reservas canceladas ni rechazadas)
        foreach (var r in reservas.Where(r => r.Pasajero?.Id == usuarioId && r.Viaje != null
                                           && r.Estado != EstadoReserva.Cancelada
                                           && r.Estado != EstadoReserva.Rechazada))
        {
            var item = CrearItem(r.Viaje, soyConductor: false);
            item.ReservaId = r.Id;
            item.EstadoReserva = r.Estado;
            item.PlazasReservadas = r.NumPlazasReservadas;
            item.EstadoPago = pagoPorReserva.TryGetValue(r.Id, out var estadoPago) ? estadoPago : null;
            items.Add(item);
        }

        // 2. Viajes que conduzco
        foreach (var v in viajes.Where(v => v.Conductor?.Id == usuarioId))
        {
            var item = CrearItem(v, soyConductor: true);
            item.PlazasLibres = v.NumPlazasDisponibles;
            item.SolicitudesPendientes = reservas.Count(r => r.Viaje?.Id == v.Id && r.Estado == EstadoReserva.Pendiente);
            items.Add(item);
        }

        return new MisViajesViewModel
        {
            // Pendientes: los que aún no han terminado ni se han cancelado
            Pendientes = items
                .Where(i => i.EstadoViaje == EstadoViaje.Publicado || i.EstadoViaje == EstadoViaje.EnCurso)
                .OrderBy(i => i.FechaHoraSalida)
                .ToList(),

            // Realizados: viajes finalizados (como conductor, o como pasajero con la reserva aceptada)
            Realizados = items
                .Where(i => i.EstadoViaje == EstadoViaje.Finalizado
                         && (i.SoyConductor || i.EstadoReserva == EstadoReserva.Aceptada))
                .OrderByDescending(i => i.FechaHoraSalida)
                .ToList()
        };
    }

    private static MiViajeItemViewModel CrearItem(Viaje v, bool soyConductor) => new()
    {
        ViajeId = v.Id,
        Origen = v.Origen?.Ciudad ?? string.Empty,
        Destino = v.Destino?.Ciudad ?? string.Empty,
        FechaHoraSalida = v.FechaHoraSalida,
        EstadoViaje = v.Estado,
        Precio = v.Precio?.Cantidad ?? 0,
        Moneda = v.Precio?.Moneda ?? EnumMoneda.EUR,
        ConductorNombre = v.Conductor?.NombreCompleto ?? string.Empty,
        SoyConductor = soyConductor
    };

    // Vista previa de un viaje pendiente (desde "Mis viajes")
    [HttpGet]
    public async Task<IActionResult> VistaPrevia(int id)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId) || usuarioId <= 0)
            return Challenge();

        var misViajes = await CargarMisViajesAsync(usuarioId);
        var item = misViajes.Pendientes.FirstOrDefault(i => i.ViajeId == id)
                ?? misViajes.Realizados.FirstOrDefault(i => i.ViajeId == id);

        // Solo se ve la vista previa de viajes propios o reservados
        if (item == null) return NotFound();

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var viaje = await unitOfWork.ViajeRepository.ReadAsync(id);
        if (viaje == null) return NotFound();

        var model = new ViajeVistaPreviaViewModel
        {
            Viaje = item,
            Observaciones = viaje.Observaciones,
            PermiteMascotas = viaje.PermiteMascotas,
            PermiteEquipaje = viaje.PermiteEquipaje
        };

        // Coche con el que suele viajar el conductor: su vehículo principal
        var conductorId = viaje.Conductor?.Id ?? 0;
        var coches = (await unitOfWork.VehiculoRepository.ReadAllAsync())
            .Where(c => c.Propietario?.Id == conductorId)
            .ToList();
        var coche = coches.FirstOrDefault(c => c.EsPrincipal) ?? coches.FirstOrDefault();
        if (coche != null)
        {
            model.CocheId = coche.Id;
            model.CocheNombre = coche.MarcaModelo;
            model.CocheColor = coche.Color;
            model.CocheMatricula = coche.Matricula;
            model.CochePlazas = coche.NumPlazas;
            model.CocheMaletas = coche.NumMaletas;
            model.CocheAnyo = coche.AnyoFabricacion;
            model.CocheEstadoComprobante = CarGo.Application.Services.VehiculoService.EstadoComprobante(coche);
        }

        return View(model);
    }
}
