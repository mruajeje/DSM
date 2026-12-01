using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

/*PROTECTED REGION ID(usingCarGo.Application.UseCases_Reserva_cancelarReserva) ENABLED START*/
// references to other libraries
/*PROTECTED REGION END*/

namespace CarGo.Application.UseCases.Reserva;

public sealed partial class ReservaUseCase
{

    public ReservaUseCase(IUnitOfWorkFactory unitOfWorkFactory)
        : this(unitOfWorkFactory.Create())
    {
    }
    public async Task CancelarReservaAsync(int p_oid, int p_usuario_oid)
    {
        /*PROTECTED REGION ID(CarGo.Application.UseCases_Reserva_cancelarReserva) ENABLED START*/
        await _unitOfWork.BeginTransactionAsync("ReservaUseCase.CancelarReservaAsync");
        try
        {
            var reserva = await _unitOfWork.ReservaRepository.ReadAsync(p_oid);

            if (reserva == null)
            {
                throw new ModelException($"La reserva con ID {p_oid} no existe.");
            }

            if (reserva.Estado == EstadoReserva.Cancelada || reserva.Estado == EstadoReserva.Rechazada)
            {
                throw new ModelException($"La reserva ya se encuentra en estado {reserva.Estado}.");
            }

            bool esPasajero = reserva.Pasajero != null && reserva.Pasajero.Id == p_usuario_oid;
            bool esConductor = reserva.Viaje != null && reserva.Viaje.Conductor != null && reserva.Viaje.Conductor.Id == p_usuario_oid;

            if (!esPasajero && !esConductor)
            {
                throw new ModelException("No tienes permisos para cancelar esta reserva.");
            }

            if (reserva.Estado == EstadoReserva.Aceptada && reserva.Viaje != null)
            {
                reserva.Viaje.NumPlazasDisponibles += reserva.NumPlazasReservadas;
                await _unitOfWork.ViajeRepository.SaveAsync(reserva.Viaje);
            }

            reserva.Estado = EstadoReserva.Cancelada;
            await _unitOfWork.ReservaRepository.SaveAsync(reserva);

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