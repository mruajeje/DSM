using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

        /*PROTECTED REGION ID(usingCarGo.Application.UseCases_Pago_rechazarReembolso) ENABLED START*/
        // references to other libraries
        /*PROTECTED REGION END*/

namespace CarGo.Application.UseCases.Pago;

public sealed partial class PagoUseCase
{
    /// <summary>
    /// El conductor dice que no a una solicitud de reembolso: el pago vuelve a "Completado"
    /// (el dinero no se devuelve) y se avisa al pasajero.
    /// </summary>
    public async Task RechazarReembolsoAsync(int p_oid, int p_conductor_oid)
    {
        /*PROTECTED REGION ID(CarGo.Application.UseCases_Pago_rechazarReembolso) ENABLED START*/
        await _unitOfWork.BeginTransactionAsync("PagoUseCase.RechazarReembolsoAsync");

        try
        {
            var pago = await _unitOfWork.PagoRepository.ReadAsync(p_oid)
                ?? throw new ModelException("Pago no encontrado.");

            var reserva = pago.Reserva;
            if (reserva?.Viaje?.Conductor is null || reserva.Viaje.Conductor.Id != p_conductor_oid)
                throw new ModelException(
                    "Solo el conductor del viaje puede rechazar un reembolso.");

            if (pago.Estado != EstadoPago.ReembolsoSolicitado)
                throw new ModelException(
                    "Este pago no tiene ninguna solicitud de reembolso pendiente.");

            pago.Estado = EstadoPago.Completado;
            await _unitOfWork.PagoRepository.SaveAsync(pago);

            if (reserva.Pasajero is not null)
            {
                var notificacion = new Notificacion
                {
                    Titulo = "Reembolso rechazado",
                    Texto = $"El conductor ha rechazado tu solicitud de reembolso del viaje de {reserva.Viaje.Origen?.Ciudad} a {reserva.Viaje.Destino?.Ciudad}.",
                    FechaHora = DateTime.Now,
                    UsuarioNotificado = reserva.Pasajero,
                };
                await _unitOfWork.NotificacionRepository.SaveAsync(notificacion);
            }

            await _unitOfWork.CommitAsync();
        }
        catch (ModelException)
        {
            await _unitOfWork.RollbackAsync();
            throw;
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackAsync();
            throw new ModelException($"No se ha podido rechazar el reembolso. {ex.Message}", ex);
        }
        /*PROTECTED REGION END*/
    }
}
