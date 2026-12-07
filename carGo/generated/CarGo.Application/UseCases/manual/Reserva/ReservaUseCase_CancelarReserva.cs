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

            Viaje? viaje = reserva.Viaje;
            Usuario? pasajero = reserva.Pasajero;
            bool estabaAceptada = reserva.Estado == EstadoReserva.Aceptada;
            bool seHaReembolsado = false;
            bool seHaSolicitadoReembolso = false;

            // 1. El pago:
            //    - Pendiente (no se cobró): se anula (se borra).
            //    - Cobrado y cancela el PASAJERO: no se devuelve solo; queda "ReembolsoSolicitado"
            //      y el conductor decide (aprobar o rechazar), porque él tiene la última palabra.
            //    - Cobrado y cancela el CONDUCTOR: se devuelve el dinero al momento.
            // "var" a propósito: dentro de este namespace, "Pago" se confunde con CarGo.Application.UseCases.Pago
            var pago = reserva.Pago;
            if (pago is not null)
            {
                if (esPasajero && pago.Estado == EstadoPago.Completado)
                {
                    pago.Estado = EstadoPago.ReembolsoSolicitado;
                    await _unitOfWork.PagoRepository.SaveAsync(pago);
                    seHaSolicitadoReembolso = true;
                }
                else if (esConductor && (pago.Estado == EstadoPago.Completado || pago.Estado == EstadoPago.ReembolsoSolicitado))
                {
                    if (string.IsNullOrWhiteSpace(pago.IdTransaccionPasarela))
                    {
                        throw new ModelException("El pago de esta reserva no tiene transacción asociada. Contacta con un administrador.");
                    }

                    var pasarela = _utils?.GetService<IPasarelaPago>()
                        ?? throw new ModelException("No se puede cancelar una reserva pagada porque la pasarela de pago no está configurada.");

                    await pasarela.ReembolsarPagoAsync(pago.IdTransaccionPasarela);
                    pago.Estado = EstadoPago.Reembolsado;
                    await _unitOfWork.PagoRepository.SaveAsync(pago);
                    seHaReembolsado = true;
                }
                else if (pago.Estado == EstadoPago.Pendiente)
                {
                    // Nunca se llegó a cobrar: se elimina para que no se pueda pagar una reserva cancelada
                    reserva.Pago = null;
                    await _unitOfWork.PagoRepository.DeleteAsync(pago);
                }
            }

            // 2. Si estaba aceptada: se devuelven las plazas y el pasajero deja de estar en el viaje
            if (estabaAceptada && viaje != null)
            {
                viaje.NumPlazasDisponibles += reserva.NumPlazasReservadas;

                if (pasajero != null)
                {
                    if (viaje.Pasajero != null)
                    {
                        foreach (var usuario in viaje.Pasajero.Where(u => u.Id == pasajero.Id).ToList())
                        {
                            viaje.Pasajero.Remove(usuario);
                        }
                    }

                    // Este es el lado que NHibernate guarda en la tabla REL_UsuarioPasajero
                    if (pasajero.Viajespasajero != null)
                    {
                        foreach (var viajePasajero in pasajero.Viajespasajero.Where(v => v.Id == viaje.Id).ToList())
                        {
                            pasajero.Viajespasajero.Remove(viajePasajero);
                        }
                    }

                    await _unitOfWork.UsuarioRepository.SaveAsync(pasajero);
                }

                await _unitOfWork.ViajeRepository.SaveAsync(viaje);
            }

            // 3. Se marca la reserva como cancelada
            reserva.Estado = EstadoReserva.Cancelada;
            await _unitOfWork.ReservaRepository.SaveAsync(reserva);

            // 4. Se avisa a la otra persona (al conductor si cancela el pasajero, y al revés)
            Usuario? destinatario = esPasajero ? viaje?.Conductor : pasajero;
            if (destinatario != null && destinatario.Id != p_usuario_oid)
            {
                string trayecto = $"{viaje?.Origen?.Ciudad} a {viaje?.Destino?.Ciudad}";
                string texto = esPasajero
                    ? $"{pasajero?.NombreCompleto} ha cancelado su reserva de {reserva.NumPlazasReservadas} plaza(s) para el viaje de {trayecto}."
                    : $"El conductor ha cancelado tu reserva para el viaje de {trayecto}.";

                if (seHaReembolsado)
                {
                    texto += " El importe pagado se ha reembolsado.";
                }
                else if (seHaSolicitadoReembolso)
                {
                    texto += " Además, solicita el reembolso de lo que pagó: puedes aprobarlo o rechazarlo desde Pagos.";
                }

                var notificacion = new Notificacion
                {
                    Titulo = "Reserva cancelada",
                    Texto = texto,
                    FechaHora = DateTime.Now,
                    UsuarioNotificado = destinatario,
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
            throw new ModelException($"No se ha podido cancelar la reserva. {ex.Message}", ex);
        }
        /*PROTECTED REGION END*/
    }
}
