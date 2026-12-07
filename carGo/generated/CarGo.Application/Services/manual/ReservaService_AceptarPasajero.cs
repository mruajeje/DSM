using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;
using CarGo.Domain.ValueObjects;

/*PROTECTED REGION ID(usingCarGo.Application.Services_Reserva_aceptarPasajero) ENABLED START*/
// references to other libraries
/*PROTECTED REGION END*/

namespace CarGo.Application.Services;

public sealed partial class ReservaService
{
    public async Task AceptarPasajeroAsync(int p_oid, int p_conductor_oid)
    {
        /*PROTECTED REGION ID(CarGo.Application.Services_Reserva_aceptarPasajero) ENABLED START*/
        await _unitOfWork.BeginTransactionAsync("ReservaService.AceptarPasajeroAsync");

        try
        {
            Reserva reserva = await _unitOfWork.ReservaRepository.ReadAsync(p_oid)
                ?? throw new ModelException("Reserva not found.");

            if (reserva.Estado != EstadoReserva.Pendiente)
            {
                throw new ModelException("Solo se pueden aceptar reservas pendientes.");
            }

            Viaje viaje = reserva.Viaje
                ?? throw new ModelException("La reserva no tiene un viaje asociado.");

            if (viaje.Estado != EstadoViaje.Publicado)
            {
                throw new ModelException("Solo se pueden aceptar reservas de viajes publicados.");
            }

            if (viaje.Conductor is null || viaje.Conductor.Id != p_conductor_oid)
            {
                throw new ModelException("Solo el conductor del viaje puede aceptar pasajeros.");
            }

            if (reserva.NumPlazasReservadas <= 0)
            {
                throw new ModelException("La reserva debe solicitar al menos una plaza.");
            }

            if (viaje.NumPlazasDisponibles < reserva.NumPlazasReservadas)
            {
                throw new ModelException("No quedan plazas suficientes en el viaje.");
            }

            viaje.NumPlazasDisponibles -= reserva.NumPlazasReservadas;
            reserva.Estado = EstadoReserva.Aceptada;

            Usuario pasajero = reserva.Pasajero
                ?? throw new ModelException("La reserva no tiene un pasajero asociado.");

            viaje.Pasajero ??= new List<Usuario>();
            if (!viaje.Pasajero.Any(u => u.Id == pasajero.Id))
            {
                viaje.Pasajero.Add(pasajero);
            }

            pasajero.Viajespasajero ??= new List<Viaje>();
            if (!pasajero.Viajespasajero.Any(v => v.Id == viaje.Id))
            {
                pasajero.Viajespasajero.Add(viaje);
            }

            // Crear el pago pendiente con el importe calculado en el servidor si aún no existe.
            // Si el viaje es gratuito (precio 0) no se crea pago: no hay nada que cobrar.
            double precioUnitario = viaje.Precio?.Cantidad ?? 0d;
            EnumMoneda moneda = viaje.Precio?.Moneda ?? EnumMoneda.EUR;
            double importeTotal = precioUnitario * reserva.NumPlazasReservadas;

            if (reserva.Pago is null && importeTotal > 0)
            {
                var pago = new Pago
                {
                    Monto = new Dinero { Moneda = moneda, Cantidad = importeTotal },
                    FechaPago = DateTime.Now,
                    Estado = EstadoPago.Pendiente,
                    Reserva = reserva
                };

                reserva.Pago = pago;
                await _unitOfWork.PagoRepository.SaveAsync(pago);
            }

            Notificacion notificacion = new Notificacion
            {
                Titulo = "Reserva aceptada",
                Texto = $"El conductor ha aceptado tu reserva de {reserva.NumPlazasReservadas} plaza(s) para el viaje de {viaje.Origen?.Ciudad} a {viaje.Destino?.Ciudad}.",
                FechaHora = DateTime.Now,
                UsuarioNotificado = pasajero,
            };

            pasajero.Notificaciones ??= new List<Notificacion>();
            pasajero.Notificaciones.Add(notificacion);

            await _unitOfWork.ReservaRepository.SaveAsync(reserva);
            await _unitOfWork.ViajeRepository.SaveAsync(viaje);
            await _unitOfWork.UsuarioRepository.SaveAsync(pasajero);
            await _unitOfWork.NotificacionRepository.SaveAsync(notificacion);

            await _unitOfWork.CommitAsync();
        }
        catch
        {
            await _unitOfWork.RollbackAsync();
            throw;
        }
        /*PROTECTED REGION END*/
    }
}