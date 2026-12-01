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
    public async Task RechazarPasajeroAsync(int p_oid, int p_conductor_oid)
    {
        /*PROTECTED REGION ID(CarGo.Application.Services_Reserva_rechazarPasajero) ENABLED START*/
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

        reserva.Estado = EstadoReserva.Rechazada;

        await _unitOfWork.ReservaRepository.SaveAsync(reserva);
        /*PROTECTED REGION END*/
    }
}