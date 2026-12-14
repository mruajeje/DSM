using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

/*PROTECTED REGION ID(usingCarGo.Application.Services_Reserva_rechazarPasajero) ENABLED START*/
// references to other libraries
/*PROTECTED REGION END*/

namespace CarGo.Application.Services;

public sealed partial class ReservaService
{
    /// <summary>Longitud máxima del motivo de rechazo (igual que la columna motivoRechazo).</summary>
    public const int MaxMotivoRechazo = 300;

    /// <param name="p_motivo">Texto opcional que el conductor escribe para el pasajero.</param>
    public async Task RechazarPasajeroAsync(int p_oid, int p_conductor_oid, string? p_motivo = null)
    {
        /*PROTECTED REGION ID(CarGo.Application.Services_Reserva_rechazarPasajero) ENABLED START*/
        await _unitOfWork.BeginTransactionAsync("ReservaService.RechazarPasajeroAsync");

        try
        {
            var reserva = await _unitOfWork.ReservaRepository.ReadAsync(p_oid);

            if (reserva == null)
            {
                throw new ModelException($"La reserva con ID {p_oid} no existe.");
            }

            if (reserva.Viaje == null || reserva.Viaje.Conductor == null || reserva.Viaje.Conductor.Id != p_conductor_oid)
            {
                throw new ModelException("Solo el conductor del viaje puede rechazar una reserva.");
            }

            if (reserva.Estado != EstadoReserva.Pendiente)
            {
                throw new ModelException($"No se puede rechazar una reserva que se encuentra en estado {reserva.Estado}.");
            }

            // El motivo es opcional: vacío o solo espacios se guarda como null
            var motivo = string.IsNullOrWhiteSpace(p_motivo) ? null : p_motivo.Trim();
            if (motivo != null && motivo.Length > MaxMotivoRechazo)
            {
                throw new ModelException($"El motivo no puede tener más de {MaxMotivoRechazo} caracteres.");
            }

            reserva.Estado = EstadoReserva.Rechazada;
            reserva.MotivoRechazo = motivo;

            await _unitOfWork.ReservaRepository.SaveAsync(reserva);

            // Avisar al pasajero, igual que se hace al aceptar
            if (reserva.Pasajero != null)
            {
                var notificacion = new Notificacion
                {
                    Titulo = "Reserva rechazada",
                    Texto = $"El conductor ha rechazado tu solicitud de reserva para el viaje de {reserva.Viaje.Origen?.Ciudad} a {reserva.Viaje.Destino?.Ciudad}."
                            + (motivo != null ? $" Motivo: {motivo}" : ""),
                    FechaHora = DateTime.Now,
                    UsuarioNotificado = reserva.Pasajero,
                };

                await _unitOfWork.NotificacionRepository.SaveAsync(notificacion);
            }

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
