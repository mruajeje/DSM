using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;

/*PROTECTED REGION ID(usingCarGo.Application.Services_Vehiculo_actualizarFoto) ENABLED START*/
// references to other libraries
/*PROTECTED REGION END*/

namespace CarGo.Application.Services;

public sealed partial class VehiculoService
{
    public async Task ActualizarFotoAsync(int p_oid, string p_foto)
    {
        /*PROTECTED REGION ID(CarGo.Application.Services_Vehiculo_actualizarFoto) ENABLED START*/
        Vehiculo vehiculo = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Vehiculo not found.");

        vehiculo.Foto = string.IsNullOrWhiteSpace(p_foto) ? null! : p_foto.Trim();

        await _repository.SaveAsync(vehiculo);
        /*PROTECTED REGION END*/
    }
}