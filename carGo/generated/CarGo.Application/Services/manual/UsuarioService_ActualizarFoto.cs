using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

/*PROTECTED REGION ID(usingCarGo.Application.Services_Usuario_actualizarFoto) ENABLED START*/
// references to other libraries
/*PROTECTED REGION END*/

namespace CarGo.Application.Services;

public sealed partial class UsuarioService
{
    public async Task ActualizarFotoAsync(int p_oid, string p_foto)
    {
        /*PROTECTED REGION ID(CarGo.Application.Services_Usuario_actualizarFoto) ENABLED START*/
        Usuario usuario = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Usuario not found.");

        usuario.Foto = string.IsNullOrWhiteSpace(p_foto) ? null! : p_foto.Trim();

        await _repository.SaveAsync(usuario);
        /*PROTECTED REGION END*/
    }
}