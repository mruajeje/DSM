// Archivo propio (no generado por HARIA): datos del dibujo del coche con sus plazas.
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

namespace CarGo.Web.ViewModels;

/// <summary>Un asiento del coche: el conductor, un pasajero con reserva aceptada o una plaza libre.</summary>
public sealed class AsientoViewModel
{
    public int? UsuarioId { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? AvatarUrl { get; set; }
    public bool Libre { get; set; }

    /// <summary>True si es la 2ª, 3ª... plaza de una misma reserva (la persona viaja con acompañantes).</summary>
    public bool Acompanante { get; set; }

    /// <summary>Plazas que ha reservado la persona (para el texto del perfil).</summary>
    public int PlazasReservadas { get; set; }

    /// <summary>Iniciales para cuando la persona no tiene foto de perfil.</summary>
    public string Iniciales
    {
        get
        {
            var partes = Nombre.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            return string.Concat(partes.Take(2).Select(p => char.ToUpperInvariant(p[0])));
        }
    }
}

/// <summary>
/// Plazas del coche de un viaje. Las plazas que pone el conductor son SIN contarle a él:
/// si ofrece 4 plazas, el coche tiene 5 asientos (conductor + 4 pasajeros).
/// </summary>
public sealed class PlazasCocheViewModel
{
    public AsientoViewModel Conductor { get; set; } = new();

    /// <summary>Asientos de pasajeros: primero los ocupados y después los libres.</summary>
    public List<AsientoViewModel> Pasajeros { get; set; } = new();

    public bool PermiteEquipaje { get; set; }
    public bool PermiteMascotas { get; set; }

    /// <summary>Si es true, al pulsar un asiento ocupado se abre el perfil (modal #modalPerfilPasajero).</summary>
    public bool ConPerfil { get; set; } = true;

    public int Ocupadas => Pasajeros.Count(p => !p.Libre);
    public int Libres => Pasajeros.Count(p => p.Libre);

    /// <summary>Máximo de asientos de pasajero que se dibujan (furgonetas grandes incluidas).</summary>
    public const int MaxPasajeros = 8;

    public static PlazasCocheViewModel Crear(Viaje viaje)
    {
        var modelo = new PlazasCocheViewModel
        {
            PermiteEquipaje = viaje.PermiteEquipaje,
            PermiteMascotas = viaje.PermiteMascotas,
            Conductor = new AsientoViewModel
            {
                UsuarioId = viaje.Conductor?.Id,
                Nombre = viaje.Conductor?.NombreCompleto ?? "Conductor",
                AvatarUrl = PantallasMovilHelper.AvatarUrl(viaje.Conductor)
            }
        };

        // Solo las reservas aceptadas ocupan asiento. Al aceptar una reserva se restan sus plazas
        // de NumPlazasDisponibles, así que plazas ofrecidas = libres + ocupadas.
        var aceptadas = (viaje.Reservas ?? new List<Reserva>())
            .Where(r => r.Estado == EstadoReserva.Aceptada && r.Pasajero != null)
            .OrderBy(r => r.FechaSolicitud)
            .ToList();

        foreach (var reserva in aceptadas)
        {
            var plazas = Math.Max(1, reserva.NumPlazasReservadas);
            for (var i = 0; i < plazas; i++)
            {
                modelo.Pasajeros.Add(new AsientoViewModel
                {
                    UsuarioId = reserva.Pasajero.Id,
                    Nombre = reserva.Pasajero.NombreCompleto,
                    AvatarUrl = PantallasMovilHelper.AvatarUrl(reserva.Pasajero),
                    Acompanante = i > 0,
                    PlazasReservadas = plazas
                });
            }
        }

        for (var i = 0; i < Math.Max(0, viaje.NumPlazasDisponibles); i++)
        {
            modelo.Pasajeros.Add(new AsientoViewModel { Nombre = "Plaza libre", Libre = true });
        }

        if (modelo.Pasajeros.Count > MaxPasajeros)
        {
            modelo.Pasajeros = modelo.Pasajeros.Take(MaxPasajeros).ToList();
        }

        return modelo;
    }

    /// <summary>
    /// Filas de asientos de pasajeros detrás de la fila delantera (en la delantera va el conductor
    /// y un pasajero). Las filas tienen como mucho 3 asientos y se reparten lo más igualadas posible.
    /// </summary>
    public List<List<AsientoViewModel>> FilasTraseras()
    {
        var resto = Pasajeros.Skip(1).ToList();
        var filas = new List<List<AsientoViewModel>>();
        if (resto.Count == 0) return filas;
        var numFilas = (int)Math.Ceiling(resto.Count / 3.0);
        var indice = 0;
        for (var f = 0; f < numFilas; f++)
        {
            var enEsta = (int)Math.Ceiling((resto.Count - indice) / (double)(numFilas - f));
            filas.Add(resto.Skip(indice).Take(enEsta).ToList());
            indice += enEsta;
        }
        return filas;
    }
}
