using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Application.Services;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

        /*PROTECTED REGION ID(usingCarGo.Application.UseCases_Pago_reembolsarPago) ENABLED START*/
        // references to other libraries
        /*PROTECTED REGION END*/

namespace CarGo.Application.UseCases.Pago;

public sealed partial class PagoUseCase
{
    public async Task ReembolsarPagoAsync(int p_oid)
    {
        /*PROTECTED REGION ID(CarGo.Application.UseCases_Pago_reembolsarPago) ENABLED START*/
        // Iniciar transacción (una sola vez)
        await _unitOfWork.BeginTransactionAsync("PagoUseCase.ReembolsarPagoAsync");

        try
        {
            // Buscar el pago
            var pago = await _unitOfWork.PagoRepository.ReadAsync(p_oid)
                ?? throw new ModelException("Pago no encontrado.");

            // Se reembolsa un pago completado (el conductor lo devuelve por su cuenta)
            // o uno cuyo reembolso ha pedido el pasajero (el conductor lo aprueba)
            if (pago.Estado != EstadoPago.Completado && pago.Estado != EstadoPago.ReembolsoSolicitado)
                throw new ModelException(
                    "Solo se pueden reembolsar pagos completados.");

            // Comprobar que tiene una transacción asociada
            if (string.IsNullOrWhiteSpace(pago.IdTransaccionPasarela))
                throw new ModelException(
                    "El pago no tiene una transacción asociada.");

            // Obtener la pasarela simulada
            var pasarela = _utils?.GetService<IPasarelaPago>()
                ?? throw new ModelException(
                    "No se ha configurado la pasarela de pago.");

            // Ejecutar el reembolso
            await pasarela.ReembolsarPagoAsync(
                pago.IdTransaccionPasarela);

            // Actualizar el estado
            pago.Estado = EstadoPago.Reembolsado;

            // Guardar los cambios
            await _unitOfWork.PagoRepository.SaveAsync(pago);

            // Si se devuelve el dinero, la reserva deja de valer: se cancela, se devuelven
            // las plazas y el pasajero sale del viaje (igual que en CancelarReserva).
            // Así un pago reembolsado siempre tiene su reserva cancelada.
            var reserva = pago.Reserva;
            var seCancelaLaReserva = reserva != null
                && (reserva.Estado == EstadoReserva.Aceptada || reserva.Estado == EstadoReserva.Pendiente);
            if (seCancelaLaReserva)
            {
                var viaje = reserva!.Viaje;
                var pasajeroReserva = reserva.Pasajero;

                if (reserva.Estado == EstadoReserva.Aceptada && viaje != null)
                {
                    viaje.NumPlazasDisponibles += reserva.NumPlazasReservadas;

                    if (pasajeroReserva != null)
                    {
                        foreach (var usuario in viaje.Pasajero.Where(u => u.Id == pasajeroReserva.Id).ToList())
                        {
                            viaje.Pasajero.Remove(usuario);
                        }

                        // Este es el lado que NHibernate guarda en la tabla REL_UsuarioPasajero
                        foreach (var viajePasajero in pasajeroReserva.Viajespasajero.Where(v => v.Id == viaje.Id).ToList())
                        {
                            pasajeroReserva.Viajespasajero.Remove(viajePasajero);
                        }

                        await _unitOfWork.UsuarioRepository.SaveAsync(pasajeroReserva);
                    }

                    await _unitOfWork.ViajeRepository.SaveAsync(viaje);
                }

                reserva.Estado = EstadoReserva.Cancelada;
                await _unitOfWork.ReservaRepository.SaveAsync(reserva);
            }

            // Avisar al pasajero de que se le ha devuelto el dinero
            if (pago.Reserva?.Pasajero is { } pasajero)
            {
                var notificacion = new Notificacion
                {
                    Titulo = "Pago reembolsado",
                    Texto = $"Se te ha devuelto el pago del viaje de {pago.Reserva.Viaje?.Origen?.Ciudad} a {pago.Reserva.Viaje?.Destino?.Ciudad}."
                            + (seCancelaLaReserva ? " Tu reserva queda cancelada y tu plaza se libera." : ""),
                    FechaHora = DateTime.Now,
                    UsuarioNotificado = pasajero,
                };
                await _unitOfWork.NotificacionRepository.SaveAsync(notificacion);
            }

            // Confirmar transacción
            await _unitOfWork.CommitAsync();
        }
        catch (ModelException)
        {
            // Errores de negocio: se deshace y el mensaje llega tal cual al usuario
            await _unitOfWork.RollbackAsync();
            throw;
        }
        catch (Exception ex)
        {
            // Errores técnicos (pasarela, base de datos): se deshace y se explica el motivo
            await _unitOfWork.RollbackAsync();
            throw new ModelException($"No se ha podido completar el reembolso. {ex.Message}", ex);
        }
        /*PROTECTED REGION END*/
    }
}
