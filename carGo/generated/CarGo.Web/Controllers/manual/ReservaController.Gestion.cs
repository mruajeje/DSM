using Microsoft.AspNetCore.Mvc;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;
using CarGo.Web.Assemblers;
using CarGo.Web.ViewModels;

namespace CarGo.Web.Controllers;

// Acciones propias (pantallas Mis reservas, Buscar reservas y Detalles). Archivo nuevo: HARIA no lo regenera.
public partial class ReservaController
{
    /// <summary>
    /// "Mis reservas": las que ha hecho el usuario como pasajero y las solicitudes de los viajes que conduce.
    /// Con "mias=true" solo las que ha hecho como pasajero. Un administrador ve además el resto.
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

        // La vista reparte esta tabla en "Mis reservas", "Solicitudes en mis viajes" y "Resto (Admin)"
        ViewData["Tabla"] = CrearTabla(entidades, usuarioId, Url.Action(nameof(Gestionar)) ?? "/Reserva/Gestionar");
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

        // Primera visita (sin nada en la URL): solo el formulario
        if (!Request.Query.Any())
        {
            return View(modelo);
        }

        if (estado is null)
        {
            ModelState.AddModelError(nameof(ReservaBuscarViewModel.Estado), "Selecciona un estado para buscar.");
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

        var resultados = (await _reservaService.ReadFilterByEstadoYFechaAsync(estado.Value, inicio, fin))
            // Igual que en Gestionar: cada usuario solo encuentra las reservas en las que participa
            .Where(r => EsParteDeLaReserva(r, usuarioId))
            .OrderByDescending(r => r.FechaSolicitud)
            .ToList();

        modelo.Buscado = true;
        modelo.Resultados = resultados.Select(ReservaAssembler.ToViewModel).ToList();
        // Tras pulsar un botón en los resultados se vuelve a esta misma búsqueda
        modelo.Tabla = CrearTabla(resultados, usuarioId, Request.PathBase + Request.Path + Request.QueryString);
        modelo.Tabla.TextoVer = "Ver";
        modelo.Tabla.Vacio = "No hay reservas con esos criterios.";
        return View(modelo);
    }

    /// <summary>
    /// El pasajero quita de su lista una reserva rechazada o cancelada.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarReserva(int p_oid)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        try
        {
            await _reservaService.EliminarReservaPasajeroAsync(p_oid, usuarioId);
            TempData["Exito"] = "Reserva eliminada de tu lista.";
        }
        catch (ModelException ex)
        {
            TempData["Error"] = ex.Message;
            return VolverAPantallaDeOrigen();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar la reserva {ReservaId}.", p_oid);
            TempData["Error"] = "No se ha podido eliminar la reserva.";
            return VolverAPantallaDeOrigen();
        }

        // La reserva ya no existe: si se borró desde su detalle, se vuelve a la lista
        var volver = Request.HasFormContentType ? Request.Form["volver"].ToString() : string.Empty;
        return volver.Contains("/Details", StringComparison.OrdinalIgnoreCase)
            ? RedirectToAction(nameof(Gestionar))
            : VolverAPantallaDeOrigen();
    }

    // ───────────── Métodos auxiliares ─────────────

    /// <summary>
    /// Los botones de las listas y del detalle envían un campo oculto "volver" con la dirección
    /// de la pantalla en la que estaba el usuario, para regresar allí después de la acción.
    /// Solo se aceptan direcciones de esta web (Url.IsLocalUrl), nunca de fuera.
    /// </summary>
    private IActionResult VolverAPantallaDeOrigen()
    {
        var volver = Request.HasFormContentType ? Request.Form["volver"].ToString() : string.Empty;
        if (!string.IsNullOrEmpty(volver) && Url.IsLocalUrl(volver))
        {
            return LocalRedirect(volver);
        }
        return RedirectToAction(nameof(Gestionar));
    }

    /// <summary>Prepara los datos que necesita el parcial _TablaReservas para unas reservas.</summary>
    private static ReservaTablaModel CrearTabla(List<Reserva> entidades, int usuarioId, string volver)
    {
        var conPago = entidades.Where(r => r.Pago is not null).ToList();
        return new ReservaTablaModel
        {
            Reservas = entidades.Select(ReservaAssembler.ToViewModel).OrderByDescending(r => r.FechaSolicitud).ToList(),
            UsuarioId = usuarioId,
            ReservasQueConduzco = entidades.Where(r => r.Viaje?.Conductor?.Id == usuarioId).Select(r => r.Id).ToHashSet(),
            // Estado del pago de cada reserva: así la lista sabe si ya está pagada y no vuelve a ofrecer "Pagar"
            EstadoPago = conPago.ToDictionary(r => r.Id, r => r.Pago!.Estado),
            PagoId = conPago.ToDictionary(r => r.Id, r => r.Pago!.Id),
            Ruta = entidades.ToDictionary(r => r.Id, r => $"{r.Viaje?.Origen?.Ciudad} - {r.Viaje?.Destino?.Ciudad}"),
            Volver = volver
        };
    }

    /// <summary>Datos de la pantalla de detalle (la acción Details del controlador generado la llama).</summary>
    private async Task<IActionResult> MostrarDetalleAsync(int id)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        // Se usa una unidad de trabajo propia para poder recorrer viaje, pagos y reseñas con la sesión abierta
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var reserva = await unitOfWork.ReservaRepository.ReadAsync(id);
        if (reserva is null) return NotFound();
        // Solo la ve el pasajero, el conductor del viaje o un administrador
        if (!EsParteDeLaReserva(reserva, usuarioId)) return Forbid();

        var viaje = reserva.Viaje;
        var conductor = viaje.Conductor;
        var resenas = await unitOfWork.ResenaRepository.ReadAllAsync();

        var papel = reserva.Pasajero?.Id == usuarioId ? "pasajero"
                  : conductor?.Id == usuarioId ? "conductor"
                  : "admin";

        var modelo = new ReservaDetalleViewModel
        {
            Id = reserva.Id,
            ViajeId = viaje.Id,
            OrigenCiudad = viaje.Origen?.Ciudad ?? string.Empty,
            OrigenDireccion = viaje.Origen?.Direccion ?? string.Empty,
            DestinoCiudad = viaje.Destino?.Ciudad ?? string.Empty,
            DestinoDireccion = viaje.Destino?.Direccion ?? string.Empty,
            OrigenLat = viaje.Origen?.Latitud ?? 0,
            OrigenLng = viaje.Origen?.Longitud ?? 0,
            DestinoLat = viaje.Destino?.Latitud ?? 0,
            DestinoLng = viaje.Destino?.Longitud ?? 0,
            PermiteMascotas = viaje.PermiteMascotas,
            PermiteEquipaje = viaje.PermiteEquipaje,
            PlazasReservadas = reserva.NumPlazasReservadas,
            PlazasDisponibles = viaje.NumPlazasDisponibles,
            FechaHoraSalida = viaje.FechaHoraSalida,
            FechaSolicitud = reserva.FechaSolicitud,
            EstadoViaje = viaje.Estado,
            EstadoReserva = reserva.Estado,
            EstadoPago = reserva.Pago?.Estado,
            PagoId = reserva.Pago?.Id,
            MotivoRechazo = reserva.MotivoRechazo,
            // Si ya hay pago se enseña su importe; si no, precio por plaza x plazas
            PrecioTotal = reserva.Pago?.Monto?.Cantidad ?? (viaje.Precio?.Cantidad ?? 0) * reserva.NumPlazasReservadas,
            Moneda = reserva.Pago?.Monto?.Moneda ?? viaje.Precio?.Moneda ?? EnumMoneda.EUR,
            ConductorNombre = conductor?.NombreCompleto ?? string.Empty,
            ConductorAvatarUrl = PantallasMovilHelper.AvatarUrl(conductor),
            ConductorValoracion = conductor is null ? null : PantallasMovilHelper.ValoracionConductor(resenas, conductor.Id),
            PasajeroNombre = reserva.Pasajero?.NombreCompleto ?? string.Empty,
            Pasajeros = viaje.Reservas
                .Where(r => r.Estado == EstadoReserva.Aceptada && r.Pasajero is not null)
                .Select(r => new PasajeroResumen(r.Pasajero.NombreCompleto, PantallasMovilHelper.AvatarUrl(r.Pasajero)))
                .ToList(),
            Papel = papel
        };

        return View("Detalle", modelo);
    }
}
