using CarGo.Application.Abstractions;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;
using CarGo.Web.ViewModels;

namespace CarGo.Web.Controllers;

// Construye los datos de la pantalla de detalle (Views/Reserva/Detalle.cshtml).
// La usan el detalle de la reserva (ReservaController) y el del pago (PagoController).
// Archivo nuevo: HARIA no lo genera.
internal static class ReservaDetalleFactory
{
    /// <summary>
    /// Hay que llamarlo con la unidad de trabajo abierta, porque recorre viaje, conductor,
    /// pasajeros, pago y reseñas de la reserva.
    /// </summary>
    public static async Task<ReservaDetalleViewModel> CrearAsync(IUnitOfWork unitOfWork, Reserva reserva, int usuarioId)
    {
        var viaje = reserva.Viaje;
        var conductor = viaje.Conductor;
        var resenas = await unitOfWork.ResenaRepository.ReadAllAsync();

        var papel = reserva.Pasajero?.Id == usuarioId ? "pasajero"
                  : conductor?.Id == usuarioId ? "conductor"
                  : "admin";

        return new ReservaDetalleViewModel
        {
            Id = reserva.Id,
            ViajeId = viaje.Id,
            OrigenCiudad = viaje.Origen?.Ciudad ?? string.Empty,
            OrigenDireccion = viaje.Origen?.Direccion ?? string.Empty,
            DestinoCiudad = viaje.Destino?.Ciudad ?? string.Empty,
            DestinoDireccion = viaje.Destino?.Direccion ?? string.Empty,
            OrigenLat = viaje.Origen?.Latitud ?? 0,
            OrigenLng = viaje.Origen?.Longitud ?? 0,
            DestinoLat = viaje.Destino?.Latitud ?? 0,
            DestinoLng = viaje.Destino?.Longitud ?? 0,
            PermiteMascotas = viaje.PermiteMascotas,
            PermiteEquipaje = viaje.PermiteEquipaje,
            PlazasReservadas = reserva.NumPlazasReservadas,
            PlazasDisponibles = viaje.NumPlazasDisponibles,
            FechaHoraSalida = viaje.FechaHoraSalida,
            FechaSolicitud = reserva.FechaSolicitud,
            EstadoViaje = viaje.Estado,
            EstadoReserva = reserva.Estado,
            EstadoPago = reserva.Pago?.Estado,
            PagoId = reserva.Pago?.Id,
            MotivoRechazo = reserva.MotivoRechazo,
            IdTransaccion = reserva.Pago?.IdTransaccionPasarela,
            FechaPago = reserva.Pago?.FechaPago,
            // Si ya hay pago se enseña su importe; si no, precio por plaza x plazas
            PrecioTotal = reserva.Pago?.Monto?.Cantidad ?? (viaje.Precio?.Cantidad ?? 0) * reserva.NumPlazasReservadas,
            Moneda = reserva.Pago?.Monto?.Moneda ?? viaje.Precio?.Moneda ?? EnumMoneda.EUR,
            ConductorNombre = conductor?.NombreCompleto ?? string.Empty,
            ConductorAvatarUrl = PantallasMovilHelper.AvatarUrl(conductor),
            ConductorValoracion = conductor is null ? null : PantallasMovilHelper.ValoracionConductor(resenas, conductor.Id),
            PasajeroNombre = reserva.Pasajero?.NombreCompleto ?? string.Empty,
            Pasajeros = viaje.Reservas
                .Where(r => r.Estado == EstadoReserva.Aceptada && r.Pasajero is not null)
                .Select(r => new PasajeroResumen(r.Pasajero.NombreCompleto, PantallasMovilHelper.AvatarUrl(r.Pasajero)))
                .ToList(),
            Papel = papel
        };
    }
}
