using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;

/*PROTECTED REGION ID(usingCarGo.Application.Services_Vehiculo_marcarPrincipal) ENABLED START*/
// references to other libraries
/*PROTECTED REGION END*/

namespace CarGo.Application.Services;

public sealed partial class VehiculoService
{
    public async Task MarcarPrincipalAsync(int p_oid, int p_usuario_oid)
    {
        /*PROTECTED REGION ID(CarGo.Application.Services_Vehiculo_marcarPrincipal) ENABLED START*/
        // Marca un coche como el principal de su dueño.
        // Cada usuario solo tiene un coche principal, así que se desmarcan los demás.

        Vehiculo vehiculo = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Vehiculo not found.");

        int propietarioId = vehiculo.Propietario?.Id ?? 0;
        if (propietarioId != p_usuario_oid)
            throw new ModelException("Solo el propietario puede elegir su vehículo principal.");

        IReadOnlyList<Vehiculo> todos = await _repository.ReadAllAsync();
        foreach (Vehiculo otro in todos.Where(v => v.Propietario?.Id == propietarioId && v.Id != vehiculo.Id && v.EsPrincipal))
        {
            otro.EsPrincipal = false;
            await _repository.SaveAsync(otro);
        }

        vehiculo.EsPrincipal = true;
        await _repository.SaveAsync(vehiculo);
        /*PROTECTED REGION END*/
    }
}
