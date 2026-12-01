using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

/*PROTECTED REGION ID(usingCarGo.Application.Services_Mensaje_enviarMensaje) ENABLED START*/
// references to other libraries
/*PROTECTED REGION END*/

namespace CarGo.Application.Services;

public sealed partial class MensajeService
{
    public async Task EnviarMensajeAsync(int p_viaje_oid, int p_remitente_oid, string p_contenido)
    {
        /*PROTECTED REGION ID(CarGo.Application.Services_Mensaje_enviarMensaje) ENABLED START*/
        if (string.IsNullOrWhiteSpace(p_contenido))
        {
            throw new ModelException("El contenido del mensaje no puede estar vacío.");
        }

        Viaje viaje = await _unitOfWork.ViajeRepository.ReadAsync(p_viaje_oid)
            ?? throw new ModelException("El viaje indicado no existe.");

        if (viaje.Estado == EstadoViaje.Cancelado)
        {
            throw new ModelException("No se pueden enviar mensajes en un viaje cancelado.");
        }

        Usuario remitente = await _unitOfWork.UsuarioRepository.ReadAsync(p_remitente_oid)
            ?? throw new ModelException("El usuario remitente no existe.");

        bool esConductor = viaje.Conductor is not null && viaje.Conductor.Id == p_remitente_oid;
        bool esPasajeroAceptado = viaje.Reservas is not null &&
            viaje.Reservas.Any(r => r.Pasajero is not null
                && r.Pasajero.Id == p_remitente_oid
                && r.Estado == EstadoReserva.Aceptada);

        if (!esConductor && !esPasajeroAceptado)
        {
            throw new ModelException("Solo el conductor o los pasajeros aceptados pueden escribir en el chat del viaje.");
        }

        var mensaje = new Mensaje
        {
            Viaje = viaje,
            Remitente = remitente,
            Contenido = p_contenido.Trim(),
            FechaHora = DateTime.Now
        };

        await _repository.SaveAsync(mensaje);
        /*PROTECTED REGION END*/
    }
}