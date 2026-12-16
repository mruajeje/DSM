using System.Text.RegularExpressions;
using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

/*PROTECTED REGION ID(usingCarGo.Application.Services_Vehiculo_subirComprobante) ENABLED START*/
// references to other libraries
/*PROTECTED REGION END*/

namespace CarGo.Application.Services;

public sealed partial class VehiculoService
{
    // ---------- Ayudas del comprobante de matrícula (las usan el servicio, la web y los tests) ----------

    /// <summary>Quita espacios y guiones y pasa a mayúsculas: "1234-bcd" -> "1234BCD".</summary>
    public static string NormalizarMatricula(string? matricula) =>
        Regex.Replace(matricula ?? string.Empty, @"[\s\-]", string.Empty).ToUpperInvariant();

    // Matrícula actual (desde 2000): 4 números + 3 consonantes (sin vocales, Ñ ni Q).
    private static readonly Regex MatriculaActual = new(@"^\d{4}[BCDFGHJKLMNPRSTVWXYZ]{3}$", RegexOptions.Compiled);
    // Matrícula provincial antigua: 1-2 letras de provincia + 4 números + 1-2 letras (ej. A1234BC).
    private static readonly Regex MatriculaProvincial = new(@"^[A-Z]{1,2}\d{4}[A-Z]{1,2}$", RegexOptions.Compiled);

    /// <summary>"1234BCD" -> "1234 BCD"; "A1234BC" -> "A 1234 BC". Si no encaja, la deja como está.</summary>
    public static string FormatearMatricula(string? matricula)
    {
        var m = NormalizarMatricula(matricula);
        var partes = Regex.Match(m, @"^([A-Z]{0,2})(\d{4})([A-Z]{1,3})$");
        if (!partes.Success) return matricula ?? string.Empty;
        return string.Join(" ", new[] { partes.Groups[1].Value, partes.Groups[2].Value, partes.Groups[3].Value }.Where(p => p.Length > 0));
    }

    /// <summary>true si la matrícula tiene formato español válido (actual o provincial antigua).</summary>
    public static bool EsMatriculaValida(string? matricula)
    {
        var m = NormalizarMatricula(matricula);
        return MatriculaActual.IsMatch(m) || MatriculaProvincial.IsMatch(m);
    }

    /// <summary>
    /// Estado del comprobante, calculado a partir de sus datos:
    /// null = no ha subido comprobante; Pendiente = subido y sin revisar;
    /// Verificado = revisado sin motivo de rechazo; Rechazado = revisado con motivo.
    /// </summary>
    public static EstadoVerificacion? EstadoComprobante(Vehiculo vehiculo)
    {
        if (string.IsNullOrWhiteSpace(vehiculo.ComprobanteMatricula)) return null;
        if (vehiculo.FechaVerificacionComprobante is null) return EstadoVerificacion.Pendiente;
        return string.IsNullOrWhiteSpace(vehiculo.MotivoRechazoComprobante)
            ? EstadoVerificacion.Verificado
            : EstadoVerificacion.Rechazado;
    }

    public async Task SubirComprobanteAsync(int p_oid, int p_usuario_oid, string p_comprobante)
    {
        /*PROTECTED REGION ID(CarGo.Application.Services_Vehiculo_subirComprobante) ENABLED START*/
        // El dueño sube el documento que demuestra que la matrícula es suya
        // (permiso de circulación o ficha técnica). Queda pendiente de que un admin lo revise.

        Vehiculo vehiculo = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Vehiculo not found.");

        var usuario = await _unitOfWork.UsuarioRepository.ReadAsync(p_usuario_oid)
            ?? throw new ModelException("Usuario not found.");

        if (vehiculo.Propietario?.Id != usuario.Id && !usuario.EsAdmin)
            throw new ModelException("Solo el propietario puede subir el comprobante de su vehículo.");

        if (string.IsNullOrWhiteSpace(p_comprobante))
            throw new ModelException("Falta el archivo del comprobante.");

        if (!EsMatriculaValida(vehiculo.Matricula))
            throw new ModelException("Corrige primero la matrícula: no tiene un formato español válido.");

        if (EstadoComprobante(vehiculo) == EstadoVerificacion.Verificado)
            throw new ModelException("La matrícula ya está verificada. Si cambias la matrícula podrás subir otro comprobante.");

        // Un comprobante nuevo vuelve a quedar pendiente de revisión
        vehiculo.ComprobanteMatricula = p_comprobante.Trim();
        vehiculo.FechaSubidaComprobante = DateTime.Now;
        vehiculo.FechaVerificacionComprobante = null;
        vehiculo.MotivoRechazoComprobante = null;

        await _repository.SaveAsync(vehiculo);
        /*PROTECTED REGION END*/
    }
}
