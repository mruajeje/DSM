using CarGo.Application.Exceptions;
using CarGo.Domain.Enums;

/*PROTECTED REGION ID(usingCarGo.Application.Services_Reserva_eliminarReservaPasajero) ENABLED START*/
// references to other libraries
/*PROTECTED REGION END*/

namespace CarGo.Application.Services;

public sealed partial class ReservaService
{
    /// <summary>
    /// El pasajero quita de su lista una reserva que ya no sirve: rechazada o cancelada.
    /// Si la reserva tenía un pago (por ejemplo, uno ya reembolsado), se borra también,
    /// porque el pago no puede existir sin su reserva. Todo va en una sola transacción.
    /// </summary>
    public async Task EliminarReservaPasajeroAsync(int p_oid, int p_pasajero_oid)
    {
        /*PROTECTED REGION ID(CarGo.Application.Services_Reserva_eliminarReservaPasajero) ENABLED START*/
        await _unitOfWork.BeginTransactionAsync("ReservaService.EliminarReservaPasajeroAsync");

        try
        {
            var reserva = await _unitOfWork.ReservaRepository.ReadAsync(p_oid)
                ?? throw new ModelException($"La reserva con ID {p_oid} no existe.");

            if (reserva.Pasajero == null || reserva.Pasajero.Id != p_pasajero_oid)
            {
                throw new ModelException("Solo el pasajero que hizo la reserva puede eliminarla.");
            }

            if (reserva.Estado != EstadoReserva.Rechazada && reserva.Estado != EstadoReserva.Cancelada)
            {
                throw new ModelException("Solo se pueden eliminar reservas rechazadas o canceladas.");
            }

            // Un pago con dinero en juego (reembolso pendiente, o pagado y sin devolver) se conserva
            if (reserva.Pago != null && reserva.Pago.Estado == EstadoPago.ReembolsoSolicitado)
            {
                throw new ModelException("Esta reserva tiene un reembolso pendiente. Espera a que el conductor lo resuelva.");
            }
            if (reserva.Pago != null && reserva.Pago.Estado == EstadoPago.Completado)
            {
                throw new ModelException("Esta reserva tiene un pago sin reembolsar, así que se conserva como justificante.");
            }

            if (reserva.Pago != null)
            {
                await _unitOfWork.PagoRepository.DeleteAsync(reserva.Pago);
                reserva.Pago = null;
            }

            // Se quita también de las listas cargadas en memoria del viaje y del pasajero
            reserva.Viaje?.Reservas.Remove(reserva);
            reserva.Pasajero.Reservas.Remove(reserva);

            await _unitOfWork.ReservaRepository.DeleteAsync(reserva);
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
