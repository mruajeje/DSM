using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Application.Services;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

        /*PROTECTED REGION ID(usingCarGo.Application.UseCases_Pago_realizarPago) ENABLED START*/
        // references to other libraries
        /*PROTECTED REGION END*/

namespace CarGo.Application.UseCases.Pago;

public sealed partial class PagoUseCase
{

    public PagoUseCase(IUnitOfWorkFactory unitOfWorkFactory)
        : this(unitOfWorkFactory.Create())
    {
    }
    public async Task RealizarPagoAsync(int p_oid)
    {
        /*PROTECTED REGION ID(CarGo.Application.UseCases_Pago_realizarPago) ENABLED START*/
        // Iniciar transacción (una sola vez)
        await _unitOfWork.BeginTransactionAsync("PagoUseCase.RealizarPagoAsync");

        try
        {
            // Buscar el pago
            var pago = await _unitOfWork.PagoRepository.ReadAsync(p_oid)
                ?? throw new ModelException("Pago no encontrado.");

            // Comprobar que el pago está pendiente
            if (pago.Estado != EstadoPago.Pendiente)
                throw new ModelException(
                    "Solo se pueden realizar pagos pendientes.");

            // No se puede pagar una reserva que ya no está aceptada (cancelada o rechazada)
            if (pago.Reserva is not null && pago.Reserva.Estado != EstadoReserva.Aceptada)
                throw new ModelException(
                    "Solo se pueden pagar reservas aceptadas por el conductor.");

            // Comprobar el importe antes de llamar a la pasarela
            if (pago.Monto is null || pago.Monto.Cantidad <= 0)
                throw new ModelException(
                    "El pago no tiene un importe válido.");

            // Obtener la pasarela simulada
            var pasarela = _utils?.GetService<IPasarelaPago>()
                ?? throw new ModelException(
                    "No se ha configurado la pasarela de pago.");

            // Ejecutar el pago
            string idTransaccion = await pasarela.RealizarPagoAsync(
                pago.Id,
                pago.Monto.Cantidad
            );

            // Guardar el identificador de la transacción, el estado y la fecha real del cobro
            pago.IdTransaccionPasarela = idTransaccion;
            pago.Estado = EstadoPago.Completado;
            pago.FechaPago = DateTime.Now;

            // Guardar los cambios
            await _unitOfWork.PagoRepository.SaveAsync(pago);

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
            throw new ModelException($"No se ha podido completar el pago. {ex.Message}", ex);
        }
        /*PROTECTED REGION END*/
    }
}
