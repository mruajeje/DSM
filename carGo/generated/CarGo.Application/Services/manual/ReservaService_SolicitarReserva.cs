
/*PROTECTED REGION ID(usingCarGo.Application.Services_Reserva_solicitarReserva) ENABLED START*/
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;
/*PROTECTED REGION END*/

namespace CarGo.Application.Services;

public sealed partial class ReservaService
{
    public async Task<Reserva> SolicitarReservaAsync(
        int viajeId,
        int pasajeroId,
        int numPlazas)
    {
        /*PROTECTED REGION ID(CarGo.Application.Services_Reserva_solicitarReserva) ENABLED START*/
        await _unitOfWork.BeginTransactionAsync(
            "ReservaService.SolicitarReservaAsync");

        try
        {
            // Comprobar que el viaje existe.
            Viaje viaje = await _unitOfWork.ViajeRepository.ReadAsync(viajeId)
                ?? throw new ModelException("El viaje no existe.");

            // Solo se permiten reservas en viajes publicados.
            if (viaje.Estado != EstadoViaje.Publicado)
            {
                throw new ModelException(
                    "Solo se pueden solicitar reservas en viajes publicados.");
            }

            // Comprobar que el pasajero existe.
            Usuario pasajero = await _unitOfWork.UsuarioRepository.ReadAsync(pasajeroId)
                ?? throw new ModelException("El pasajero no existe.");

            // Impedir que el conductor reserve su propio viaje.
            if (viaje.Conductor is null || viaje.Conductor.Id == pasajeroId)
            {
                throw new ModelException(
                    "No puedes solicitar una reserva en tu propio viaje.");
            }

            // Validar el número de plazas.
            if (numPlazas <= 0)
            {
                throw new ModelException(
                    "Debes solicitar al menos una plaza.");
            }

            if (numPlazas > viaje.NumPlazasDisponibles)
            {
                throw new ModelException(
                    "No hay suficientes plazas disponibles.");
            }

            // Consultar las solicitudes anteriores.
            var reservasAnteriores =
                await _unitOfWork.ReservaRepository
                    .ReadByViajeYPasajeroAsync(viajeId, pasajeroId);

            // Solo se permite repetir si las anteriores fueron rechazadas.
            if (reservasAnteriores.Any(r =>
                r.Estado != EstadoReserva.Rechazada))
            {
                throw new ModelException(
                    "Ya tienes una reserva para este viaje que no ha sido rechazada.");
            }

            // Crear la reserva con los datos establecidos por el servidor.
            Reserva reserva = new Reserva
            {
                NumPlazasReservadas = numPlazas,
                Estado = EstadoReserva.Pendiente,
                FechaSolicitud = DateTime.Now,
                Viaje = viaje,
                Pasajero = pasajero
            };

            await _unitOfWork.ReservaRepository.SaveAsync(reserva);

            // Avisar al conductor de que tiene una solicitud nueva que aceptar o rechazar.
            Notificacion notificacion = new Notificacion
            {
                Titulo = "Nueva solicitud de reserva",
                Texto = $"{pasajero.NombreCompleto} quiere reservar {numPlazas} plaza(s) en tu viaje de {viaje.Origen?.Ciudad} a {viaje.Destino?.Ciudad}.",
                FechaHora = DateTime.Now,
                UsuarioNotificado = viaje.Conductor,
            };

            await _unitOfWork.NotificacionRepository.SaveAsync(notificacion);

            await _unitOfWork.CommitAsync();

            return reserva;
        }
        catch
        {
            await _unitOfWork.RollbackAsync();
            throw;
        }
        /*PROTECTED REGION END*/
    }
}
