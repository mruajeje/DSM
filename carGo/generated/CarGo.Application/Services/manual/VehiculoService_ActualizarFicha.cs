using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;

/*PROTECTED REGION ID(usingCarGo.Application.Services_Vehiculo_actualizarFicha) ENABLED START*/
// references to other libraries
/*PROTECTED REGION END*/

namespace CarGo.Application.Services;

public sealed partial class VehiculoService
{
    public async Task ActualizarFichaAsync(int p_oid, int p_numPlazas, int p_numMaletas, bool p_aceptaViajesLargos, int p_anyoFabricacion, int p_kilometraje, string p_color, string p_combustible, DateTime p_fechaUltimaRevision, string p_historialReparaciones)
    {
        /*PROTECTED REGION ID(CarGo.Application.Services_Vehiculo_actualizarFicha) ENABLED START*/
        // Guarda la ficha técnica del coche (plazas, maletas, año, kilómetros, revisiones...).
        // Los números a 0 y la fecha mínima significan "sin indicar" y se guardan como null.

        Vehiculo vehiculo = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Vehiculo not found.");

        // Plazas para pasajeros: un turismo normal tiene entre 1 y 8
        if (p_numPlazas < 0 || p_numPlazas > 8)
            throw new ModelException("Las plazas para pasajeros deben estar entre 1 y 8.");

        if (p_numMaletas < 0 || p_numMaletas > 10)
            throw new ModelException("El número de maletas debe estar entre 0 y 10.");

        // El año no puede ser anterior a 1950 ni posterior al año que viene
        int anyoMaximo = DateTime.Today.Year + 1;
        if (p_anyoFabricacion != 0 && (p_anyoFabricacion < 1950 || p_anyoFabricacion > anyoMaximo))
            throw new ModelException($"El año de fabricación debe estar entre 1950 y {anyoMaximo}.");

        if (p_kilometraje < 0 || p_kilometraje > 2_000_000)
            throw new ModelException("Los kilómetros deben estar entre 0 y 2.000.000.");

        bool hayFecha = p_fechaUltimaRevision != DateTime.MinValue;
        if (hayFecha && p_fechaUltimaRevision.Date > DateTime.Today)
            throw new ModelException("La fecha de la última revisión no puede estar en el futuro.");

        if (hayFecha && p_anyoFabricacion != 0 && p_fechaUltimaRevision.Year < p_anyoFabricacion)
            throw new ModelException("La última revisión no puede ser anterior al año de fabricación.");

        vehiculo.NumPlazas = p_numPlazas == 0 ? null : p_numPlazas;
        vehiculo.NumMaletas = p_numMaletas;
        vehiculo.AceptaViajesLargos = p_aceptaViajesLargos;
        vehiculo.AnyoFabricacion = p_anyoFabricacion == 0 ? null : p_anyoFabricacion;
        vehiculo.Kilometraje = p_kilometraje;
        vehiculo.Color = Limpiar(p_color);
        vehiculo.Combustible = Limpiar(p_combustible);
        vehiculo.FechaUltimaRevision = hayFecha ? p_fechaUltimaRevision.Date : null;
        vehiculo.HistorialReparaciones = Limpiar(p_historialReparaciones);

        await _repository.SaveAsync(vehiculo);

        static string? Limpiar(string? texto) =>
            string.IsNullOrWhiteSpace(texto) ? null : texto.Trim();
        /*PROTECTED REGION END*/
    }
}
