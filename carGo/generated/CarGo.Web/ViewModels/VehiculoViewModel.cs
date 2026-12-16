using System.ComponentModel.DataAnnotations;

namespace CarGo.Web.ViewModels;

public sealed class VehiculoViewModel : IValidatableObject
{
    /*PROTECTED REGION ID(VehiculoViewModel_generated) START*/
    [Key]
    public int Id { get; set; }

    [Required(ErrorMessage = "Debes indicar {0}.")]
    [Display(Name = "Marca y modelo")]
    public string MarcaModelo { get; set; } = string.Empty;

    [Required(ErrorMessage = "Debes indicar {0}.")]
    [Display(Name = "Matrícula")]
    public string Matricula { get; set; } = string.Empty;

    [UIHint("HariaReadOnly:Edit")]
    [Display(Name = "Información adicional")]
    public string? InformacionAdicional { get; set; }

    [Required(ErrorMessage = "Debes indicar {0}.")]
    [UIHint("HariaAssociation")]
    [Display(Name = "Propietario")]
    public int? PropietarioId { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public List<Microsoft.AspNetCore.Mvc.Rendering.SelectListItem> PropietarioOptions { get; set; } = new();
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, UIHint("HariaAssociationLabel"), Display(Name = "Propietario")]
    public string? PropietarioLabel { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var result in ValidateAdditional(validationContext)) yield return result;
    }
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(VehiculoViewModel_manual) ENABLED START*/
    public Microsoft.AspNetCore.Http.IFormFile? Foto { get; set; }

    // ----- Ficha técnica del coche (operación actualizarFicha) -----
    [Range(1, 8, ErrorMessage = "Las plazas para pasajeros deben estar entre {1} y {2}.")]
    [Display(Name = "Plazas para pasajeros")]
    public int? NumPlazas { get; set; } = 4;

    [Range(0, 10, ErrorMessage = "Las maletas deben estar entre {1} y {2}.")]
    [Display(Name = "Maletas")]
    public int? NumMaletas { get; set; } = 2;

    [Display(Name = "Acepta viajes largos")]
    public bool AceptaViajesLargos { get; set; }

    [Display(Name = "Vehículo principal")]
    public bool EsPrincipal { get; set; }

    [Display(Name = "Año de fabricación")]
    public int? AnyoFabricacion { get; set; }

    [Range(0, 2_000_000, ErrorMessage = "Los kilómetros deben estar entre {1} y {2}.")]
    [Display(Name = "Kilómetros")]
    public int? Kilometraje { get; set; }

    [StringLength(30)]
    [Display(Name = "Color")]
    public string? Color { get; set; }

    [StringLength(30)]
    [Display(Name = "Combustible")]
    public string? Combustible { get; set; }

    [DataType(DataType.Date)]
    [Display(Name = "Última revisión / ITV")]
    public DateTime? FechaUltimaRevision { get; set; }

    [StringLength(1000)]
    [Display(Name = "Reparaciones")]
    public string? HistorialReparaciones { get; set; }

    // Ruta pública de la foto guardada (solo lectura, la pone el servidor)
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public string? FotoUrl { get; set; }

    // Años de antigüedad del coche (para mostrarlo en la ficha)
    public int? Antiguedad => AnyoFabricacion is int anyo ? Math.Max(0, DateTime.Today.Year - anyo) : null;

    // Lista de reparaciones: una por línea
    public IReadOnlyList<string> Reparaciones =>
        string.IsNullOrWhiteSpace(HistorialReparaciones)
            ? Array.Empty<string>()
            : HistorialReparaciones.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    // Revisión hecha en el último año
    public bool RevisionAlDia => FechaUltimaRevision is DateTime f && f >= DateTime.Today.AddYears(-1);

    private IEnumerable<ValidationResult> ValidateAdditional(ValidationContext validationContext)
    {
        int anyoMaximo = DateTime.Today.Year + 1;
        if (AnyoFabricacion is int anyo && (anyo < 1950 || anyo > anyoMaximo))
        {
            yield return new ValidationResult(
                $"El año de fabricación debe estar entre 1950 y {anyoMaximo}.",
                new[] { nameof(AnyoFabricacion) });
        }

        if (FechaUltimaRevision is DateTime revision && revision.Date > DateTime.Today)
        {
            yield return new ValidationResult(
                "La fecha de la última revisión no puede estar en el futuro.",
                new[] { nameof(FechaUltimaRevision) });
        }

        if (!string.IsNullOrWhiteSpace(MarcaModelo) && MarcaModelo.Trim().Length < 2)
        {
            yield return new ValidationResult(
                "La marca y modelo debe tener al menos 2 caracteres.",
                new[] { nameof(MarcaModelo) });
        }

        if (!string.IsNullOrWhiteSpace(Matricula) && Matricula.Trim().Length > MaxLongitudMatricula)
        {
            yield return new ValidationResult(
                $"La matrícula no puede tener más de {MaxLongitudMatricula} caracteres.",
                new[] { nameof(Matricula) });
        }
        else if (!string.IsNullOrWhiteSpace(Matricula) && !CarGo.Application.Services.VehiculoService.EsMatriculaValida(Matricula))
        {
            yield return new ValidationResult(
                "La matrícula no tiene un formato válido. Escríbela como 1234 BCD (4 números y 3 consonantes) o, si es antigua, como A 1234 BC.",
                new[] { nameof(Matricula) });
        }
    }

    // "AB 1234 CD" es la matrícula más larga posible (con espacios): 10 caracteres
    public const int MaxLongitudMatricula = 10;

    // ----- Comprobante de matrícula (solo lectura, lo pone el servidor) -----
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public CarGo.Domain.Enums.EstadoVerificacion? EstadoComprobante { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public DateTime? FechaSubidaComprobante { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public DateTime? FechaVerificacionComprobante { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public string? MotivoRechazoComprobante { get; set; }
    [Microsoft.AspNetCore.Mvc.ModelBinding.BindNever, Microsoft.AspNetCore.Mvc.ModelBinding.Validation.ValidateNever]
    public string? ComprobanteNombre { get; set; }

    public bool MatriculaVerificada => EstadoComprobante == CarGo.Domain.Enums.EstadoVerificacion.Verificado;

    // "1234BCD" -> "1234 BCD"; "A1234BC" -> "A 1234 BC"
    public string MatriculaFormateada => CarGo.Application.Services.VehiculoService.FormatearMatricula(Matricula);
    /*PROTECTED REGION END*/
}