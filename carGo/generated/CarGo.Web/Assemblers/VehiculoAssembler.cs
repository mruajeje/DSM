// HARIA-WEB MVC managed assembler
using CarGo.Domain.Entities;

namespace CarGo.Web.Assemblers;

public static class VehiculoAssembler
{
    /*PROTECTED REGION ID(VehiculoAssembler_method_ToViewModel) START*/
    public static CarGo.Web.ViewModels.VehiculoViewModel ToViewModel(Vehiculo entity) =>
        new()
        {
            Id = entity.Id,
            MarcaModelo = entity.MarcaModelo,
            Matricula = entity.Matricula,
            InformacionAdicional = entity.InformacionAdicional,
            PropietarioId = entity.Propietario?.Id,
            PropietarioLabel = entity.Propietario is null ? null : Convert.ToString(entity.Propietario.NombreCompleto, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty,
        };
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(VehiculoAssembler_method_ApplyToEntity) START*/
    public static void ApplyToEntity(CarGo.Web.ViewModels.VehiculoViewModel model, Vehiculo entity)
    {
        // Use validated input and a server-loaded entity. Persist through Application.
        // Identifiers, secrets and stored file paths are never copied from the client.
        ArgumentNullException.ThrowIfNull(model);
        ArgumentNullException.ThrowIfNull(entity);
        entity.MarcaModelo = model.MarcaModelo;
        entity.Matricula = model.Matricula;
        entity.InformacionAdicional = model.InformacionAdicional;
    }
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(VehiculoAssembler_custom) ENABLED START*/
    // ViewModel completo: datos generados + ficha técnica + foto.
    public static CarGo.Web.ViewModels.VehiculoViewModel ToViewModelConFicha(Vehiculo entity)
    {
        var model = ToViewModel(entity);
        model.NumPlazas = entity.NumPlazas;
        model.NumMaletas = entity.NumMaletas;
        model.AceptaViajesLargos = entity.AceptaViajesLargos;
        model.EsPrincipal = entity.EsPrincipal;
        model.AnyoFabricacion = entity.AnyoFabricacion;
        model.Kilometraje = entity.Kilometraje;
        model.Color = entity.Color;
        model.Combustible = entity.Combustible;
        model.FechaUltimaRevision = entity.FechaUltimaRevision;
        model.HistorialReparaciones = entity.HistorialReparaciones;
        model.FotoUrl = string.IsNullOrWhiteSpace(entity.Foto) ? null : entity.Foto;
        model.EstadoComprobante = CarGo.Application.Services.VehiculoService.EstadoComprobante(entity);
        model.FechaSubidaComprobante = entity.FechaSubidaComprobante;
        model.FechaVerificacionComprobante = entity.FechaVerificacionComprobante;
        model.MotivoRechazoComprobante = entity.MotivoRechazoComprobante;
        model.ComprobanteNombre = entity.ComprobanteMatricula;
        return model;
    }
    /*PROTECTED REGION END*/
}
