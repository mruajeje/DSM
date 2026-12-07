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

            // Comprobar que está completado
            if (pago.Estado != EstadoPago.Completado)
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
