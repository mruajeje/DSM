using Microsoft.AspNetCore.Mvc;
using CarGo.Domain.Enums;
using CarGo.Web.Assemblers;
using CarGo.Web.ViewModels;

namespace CarGo.Web.Controllers;

// Acciones propias (pantallas de gestión y búsqueda). Archivo nuevo: HARIA no lo regenera.
public partial class ReservaController
{
    /// <summary>
    /// Reservas del usuario: las que ha hecho como pasajero y las de los viajes que conduce.
    /// Con "mias=true" solo las que ha hecho como pasajero. Un administrador ve todas.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Gestionar(bool mias = false)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        var entidades = (await _reservaService.ReadAllAsync())
            .Where(r => EsParteDeLaReserva(r, usuarioId))
            .ToList();

        if (mias)
        {
            entidades = entidades.Where(r => r.Pasajero?.Id == usuarioId).ToList();
        }

        // Ids de las reservas de viajes que conduce este usuario: solo en esas salen Aceptar/Rechazar
        ViewData["ReservasQueConduzco"] = entidades
            .Where(r => r.Viaje?.Conductor?.Id == usuarioId)
            .Select(r => r.Id)
            .ToHashSet();

        // Estado del pago de cada reserva: así la lista sabe si ya está pagada y no vuelve a ofrecer "Pagar"
        var conPago = entidades.Where(r => r.Pago is not null).ToList();
        ViewData["EstadoPagoPorReserva"] = conPago.ToDictionary(r => r.Id, r => r.Pago!.Estado);
        ViewData["PagoIdPorReserva"] = conPago.ToDictionary(r => r.Id, r => r.Pago!.Id);

        ViewData["Mias"] = mias;
        return View(entidades
            .Select(ReservaAssembler.ToViewModel)
            .OrderByDescending(r => r.FechaSolicitud)
            .ToList());
    }

    [HttpGet]
    public async Task<IActionResult> Buscar(EstadoReserva? estado, DateTime? desde, DateTime? hasta)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        var modelo = new ReservaBuscarViewModel { Estado = estado, Desde = desde, Hasta = hasta };

        if (desde.HasValue && hasta.HasValue && desde.Value.Date > hasta.Value.Date)
        {
            ModelState.AddModelError(string.Empty, "La fecha «desde» no puede ser posterior a «hasta».");
            return View(modelo);
        }

        // Sin estado elegido solo se muestra el formulario
        if (estado is null)
        {
            return View(modelo);
        }

        // El filtro del modelo trata "hasta" como exclusivo, así que se suma un día
        // para que la fecha elegida en el formulario cuente como incluida.
        var inicio = (desde ?? DateTime.Today.AddMonths(-1)).Date;
        var fin = (hasta ?? DateTime.Today).Date.AddDays(1);

        if (inicio >= fin)
        {
            ModelState.AddModelError(string.Empty, "La fecha «desde» no puede ser posterior a «hasta».");
            return View(modelo);
        }

        var resultados = await _reservaService.ReadFilterByEstadoYFechaAsync(estado.Value, inicio, fin);
        modelo.Buscado = true;
        // Igual que en Gestionar: cada usuario solo encuentra las reservas en las que participa
        modelo.Resultados = resultados
            .Where(r => EsParteDeLaReserva(r, usuarioId))
            .Select(ReservaAssembler.ToViewModel)
            .ToList();
        return View(modelo);
    }
}
