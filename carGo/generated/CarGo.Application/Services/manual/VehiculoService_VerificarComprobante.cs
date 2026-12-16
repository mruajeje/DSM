using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

/*PROTECTED REGION ID(usingCarGo.Application.Services_Vehiculo_verificarComprobante) ENABLED START*/
// references to other libraries
/*PROTECTED REGION END*/

namespace CarGo.Application.Services;

public sealed partial class VehiculoService
{
    /// <summary>Longitud máxima del motivo de rechazo del comprobante.</summary>
    public const int MaxMotivoComprobante = 300;

    public async Task VerificarComprobanteAsync(int p_oid, int p_admin_oid, bool p_aprobado, string p_motivo)
    {
        /*PROTECTED REGION ID(CarGo.Application.Services_Vehiculo_verificarComprobante) ENABLED START*/
        // Un administrador revisa el comprobante: lo aprueba o lo rechaza con un motivo.
        // Al dueño le llega una notificación con el resultado.
        await _unitOfWork.BeginTransactionAsync("VehiculoService.VerificarComprobanteAsync");

        try
        {
            Vehiculo vehiculo = await _repository.ReadAsync(p_oid)
                ?? throw new ModelException("Vehiculo not found.");

            var admin = await _unitOfWork.UsuarioRepository.ReadAsync(p_admin_oid);
            if (admin == null || !admin.EsAdmin)
                throw new ModelException("Solo un administrador puede revisar comprobantes.");

            var estado = EstadoComprobante(vehiculo);
            if (estado == null)
                throw new ModelException("Este vehículo no tiene ningún comprobante subido.");
            if (estado != EstadoVerificacion.Pendiente)
                throw new ModelException("Este comprobante ya está revisado.");

            var motivo = string.IsNullOrWhiteSpace(p_motivo) ? null : p_motivo.Trim();
            if (!p_aprobado && motivo == null)
                throw new ModelException("Escribe el motivo del rechazo para que el dueño sepa qué corregir.");
            if (motivo != null && motivo.Length > MaxMotivoComprobante)
                throw new ModelException($"El motivo no puede tener más de {MaxMotivoComprobante} caracteres.");

            vehiculo.FechaVerificacionComprobante = DateTime.Now;
            vehiculo.MotivoRechazoComprobante = p_aprobado ? null : motivo;
            await _repository.SaveAsync(vehiculo);

            if (vehiculo.Propietario != null)
            {
                var notificacion = new Notificacion
                {
                    Titulo = p_aprobado ? "Matrícula verificada" : "Comprobante rechazado",
                    Texto = p_aprobado
                        ? $"Hemos comprobado la matrícula {FormatearMatricula(vehiculo.Matricula)} de tu {vehiculo.MarcaModelo}. Tus pasajeros verán el sello de vehículo verificado."
                        : $"No hemos podido verificar la matrícula {FormatearMatricula(vehiculo.Matricula)} de tu {vehiculo.MarcaModelo}. Motivo: {motivo} Puedes subir otro comprobante desde la ficha del coche.",
                    FechaHora = DateTime.Now,
                    UsuarioNotificado = vehiculo.Propietario,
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
