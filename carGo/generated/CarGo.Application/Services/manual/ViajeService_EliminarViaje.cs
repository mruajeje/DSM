using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

/*PROTECTED REGION ID(usingCarGo.Application.Services_Viaje_eliminarViaje) ENABLED START*/
// references to other libraries
/*PROTECTED REGION END*/

namespace CarGo.Application.Services;

public sealed partial class ViajeService
{
    public async Task EliminarViajeAsync(int p_oid)
    {
        /*PROTECTED REGION ID(CarGo.Application.Services_Viaje_eliminarViaje) ENABLED START*/
        // Buscar el viaje
        Viaje entity = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("El viaje no existe.");

        // No se borra un viaje con datos de otras personas: se perderían sus reservas,
        // pagos, mensajes o reseñas. En ese caso hay que cancelarlo, no borrarlo.
        bool tieneDatos = (entity.Reservas?.Count ?? 0) > 0
                          || (entity.Pasajero?.Count ?? 0) > 0
                          || (entity.Mensajes?.Count ?? 0) > 0
                          || (entity.Resenas?.Count ?? 0) > 0;

        if (tieneDatos)
        {
            throw new ModelException(
                "No se puede eliminar el viaje porque tiene reservas, pasajeros, mensajes o reseñas. Si ya no vas a hacerlo, cancélalo.");
        }

        await _repository.DeleteAsync(entity);
        /*PROTECTED REGION END*/
    }
}
