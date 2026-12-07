using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

        /*PROTECTED REGION ID(usingCarGo.Application.UseCases_Pago_solicitarReembolso) ENABLED START*/
        // references to other libraries
        /*PROTECTED REGION END*/

namespace CarGo.Application.UseCases.Pago;

public sealed partial class PagoUseCase
{
    /// <summary>
    /// El pasajero que pagó pide que le devuelvan el dinero. No se devuelve nada todavía:
    /// el pago pasa a "ReembolsoSolicitado" y se avisa al conductor, que decide (aprobar o rechazar).
    /// </summary>
    public async Task SolicitarReembolsoAsync(int p_oid, int p_usuario_oid)
    {
        /*PROTECTED REGION ID(CarGo.Application.UseCases_Pago_solicitarReembolso) ENABLED START*/
        await _unitOfWork.BeginTransactionAsync("PagoUseCase.SolicitarReembolsoAsync");

        try
        {
            var pago = await _unitOfWork.PagoRepository.ReadAsync(p_oid)
                ?? throw new ModelException("Pago no encontrado.");

            var reserva = pago.Reserva;
            if (reserva?.Pasajero is null || reserva.Pasajero.Id != p_usuario_oid)
                throw new ModelException(
                    "Solo el pasajero que ha pagado puede solicitar el reembolso.");

            if (pago.Estado == EstadoPago.ReembolsoSolicitado)
                throw new ModelException(
                    "Ya has solicitado el reembolso de este pago. El conductor tiene que responder.");

            if (pago.Estado != EstadoPago.Completado)
                throw new ModelException(
                    "Solo se puede solicitar el reembolso de un pago completado.");

            pago.Estado = EstadoPago.ReembolsoSolicitado;
            await _unitOfWork.PagoRepository.SaveAsync(pago);

            // Aviso al conductor: él tiene la última palabra
            var conductor = reserva.Viaje?.Conductor;
            if (conductor is not null)
            {
                var notificacion = new Notificacion
                {
                    Titulo = "Solicitud de reembolso",
                    Texto = $"{reserva.Pasajero.NombreCompleto} ha solicitado el reembolso de su pago para el viaje de {reserva.Viaje?.Origen?.Ciudad} a {reserva.Viaje?.Destino?.Ciudad}. Puedes aprobarlo o rechazarlo desde Pagos.",
                    FechaHora = DateTime.Now,
                    UsuarioNotificado = conductor,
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
            throw new ModelException($"No se ha podido solicitar el reembolso. {ex.Message}", ex);
        }
        /*PROTECTED REGION END*/
    }
}
