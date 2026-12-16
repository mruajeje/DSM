using System.Collections.Generic;
using System.Runtime.CompilerServices;

namespace CarGo.Domain.Entities;

public partial class Vehiculo
{
    public virtual int Id { get; set; }
    public virtual string MarcaModelo { get; set; } = string.Empty;
    public virtual string Matricula { get; set; } = string.Empty;
    public virtual string? InformacionAdicional { get; set; }
    public virtual string? Foto { get; set; }
    public virtual int? NumPlazas { get; set; }
    public virtual int? NumMaletas { get; set; }
    public virtual bool AceptaViajesLargos { get; set; }
    public virtual bool EsPrincipal { get; set; }
    public virtual int? AnyoFabricacion { get; set; }
    public virtual int? Kilometraje { get; set; }
    public virtual string? Color { get; set; }
    public virtual string? Combustible { get; set; }
    public virtual DateTime? FechaUltimaRevision { get; set; }
    public virtual string? HistorialReparaciones { get; set; }
    public virtual string? ComprobanteMatricula { get; set; }
    public virtual DateTime? FechaSubidaComprobante { get; set; }
    public virtual DateTime? FechaVerificacionComprobante { get; set; }
    public virtual string? MotivoRechazoComprobante { get; set; }
    public virtual Usuario Propietario { get; set; } = null!;

    private bool HasDefaultIdentity() => EqualityComparer<int>.Default.Equals(Id, default);

    public override bool Equals(object? obj) => ReferenceEquals(this, obj) || obj is Vehiculo other && !HasDefaultIdentity() && !other.HasDefaultIdentity() && EqualityComparer<int>.Default.Equals(Id, other.Id);
    public override int GetHashCode() => HasDefaultIdentity() ? RuntimeHelpers.GetHashCode(this) : EqualityComparer<int>.Default.GetHashCode(Id);
}
