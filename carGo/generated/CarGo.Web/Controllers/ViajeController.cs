// HARIA-WEB MVC managed controller
/*PROTECTED REGION ID(ViajeController_usings) START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CarGo.Domain.Entities;
using CarGo.Application.Services;
using CarGo.Application.Exceptions;
using CarGo.Web.Assemblers;
using CarGo.Web.ViewModels;

using CarGo.Domain.Enums;
using CarGo.Domain.ValueObjects;
/*PROTECTED REGION END*/

namespace CarGo.Web.Controllers;

/*PROTECTED REGION ID(ViajeController_class_attributes) ENABLED START*/
[Authorize]
/*PROTECTED REGION END*/
public partial class ViajeController : Controller
{
    /*PROTECTED REGION ID(ViajeController_dependencies) ENABLED START*/
private readonly ViajeService _viajeService;
private readonly MensajeService _mensajeService;
private readonly ILogger<ViajeController> _logger;
private readonly CarGo.Application.Abstractions.IUnitOfWorkFactory _formUnitOfWorkFactory;
[HttpGet]
    public async Task<IActionResult> MisViajes()
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioActualId) || usuarioActualId <= 0)
        {
            return Challenge();
        }

        await using var unitOfWork = _formUnitOfWorkFactory.Create();

        // 1. Obtener reservas donde el usuario actual es pasajero (no canceladas/rechazadas)
        var todasReservas = await unitOfWork.ReservaRepository.ReadAllAsync();
        var viajesReservadosComoPasajero = todasReservas
            .Where(r => r.Pasajero?.Id == usuarioActualId
                     && r.Viaje != null
                     && r.Estado != EstadoReserva.Cancelada
                     && r.Estado != EstadoReserva.Rechazada)
            .Select(r => r.Viaje!)
            .ToList();

        // 2. Obtener viajes donde el usuario actual es el conductor
        var todosViajes = await unitOfWork.ViajeRepository.ReadAllAsync();
        var viajesComoConductor = todosViajes
            .Where(v => v.Conductor?.Id == usuarioActualId)
            .ToList();

        // Unir ambos sin duplicados
        var misViajes = viajesReservadosComoPasajero
            .Concat(viajesComoConductor)
            .GroupBy(v => v.Id)
            .Select(g => g.First())
            .ToList();

        // 3. Separar en Futuros viajes (activos) y Viajes realizados (finalizados)
        var futuros = misViajes
            .Where(v => v.Estado != EstadoViaje.Finalizado && v.Estado != EstadoViaje.Cancelado)
            .OrderBy(v => v.FechaHoraSalida)
            .Select(ViajeAssembler.ToViewModel)
            .ToList();

        var realizados = misViajes
            .Where(v => v.Estado == EstadoViaje.Finalizado)
            .OrderByDescending(v => v.FechaHoraSalida)
            .Select(ViajeAssembler.ToViewModel)
            .ToList();

        ViewBag.FuturosViajes = futuros;
        ViewBag.ViajesRealizados = realizados;

        return View();
    }
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CambiarEstado(int id, EstadoViaje nuevoEstado)
        {
            await using var unitOfWork = _formUnitOfWorkFactory.Create();
            var service = new ViajeService(unitOfWork);
            var entity = await service.ReadOIDViajeDefaultAsync(id);
            if (entity == null) return NotFound();

            int.TryParse(User.Identity?.Name, out var usuarioActualId);
            if (!User.IsInRole("Admin") && entity.Conductor?.Id != usuarioActualId)
            {
                return Forbid();
            }

            await unitOfWork.BeginTransactionAsync("MVC.Viaje.CambiarEstado");
            try
            {
                entity.Estado = nuevoEstado;
                await service.ModifierViajeDefaultAsync(entity);
                await unitOfWork.CommitAsync();

                TempData["SuccessMessage"] = nuevoEstado == EstadoViaje.Finalizado
                    ? "Viaje finalizado correctamente."
                    : "Viaje marcado como empezado.";
            }
            catch (Exception ex)
            {
                await unitOfWork.RollbackAsync();
                TempData["ErrorMessage"] = "No se pudo cambiar el estado: " + ex.Message;
            }

            return nuevoEstado == EstadoViaje.Finalizado
                ? RedirectToAction(nameof(MisViajes))
                : RedirectToAction(nameof(Details), new { id });
    }
public ViajeController(
    ViajeService viajeService,
    MensajeService mensajeService,
    CarGo.Application.Abstractions.IUnitOfWorkFactory formUnitOfWorkFactory,
    ILogger<ViajeController>? logger = null)
{
    _viajeService = viajeService;
    _mensajeService = mensajeService;
    _formUnitOfWorkFactory = formUnitOfWorkFactory;
    _logger = logger ?? global::Microsoft.Extensions.Logging.Abstractions.NullLogger<ViajeController>.Instance;
}
/*PROTECTED REGION END*/
    [HttpGet]
    /*PROTECTED REGION ID(ViajeController_Index_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Index([FromQuery] ViajeBuscarViewModel? filtro)
    {
    /*PROTECTED REGION ID(ViajeController_Index_GET_body) ENABLED START*/
        filtro ??= new ViajeBuscarViewModel();

        if (filtro.PrecioMinimo.HasValue && filtro.PrecioMaximo.HasValue && filtro.PrecioMinimo.Value > filtro.PrecioMaximo.Value)
        {
            ModelState.AddModelError(nameof(filtro.PrecioMinimo), "El precio mínimo no puede superar al precio máximo.");
        }

        if (filtro.FechaDesde.HasValue && filtro.FechaHasta.HasValue && filtro.FechaDesde.Value > filtro.FechaHasta.Value)
        {
            ModelState.AddModelError(nameof(filtro.FechaDesde), "La fecha inicial no puede ser posterior a la fecha final.");
        }

        if (!ModelState.IsValid)
        {
            filtro.Resultados = new List<ViajeViewModel>();
            return View(filtro);
        }

        filtro.Resultados = await EjecutarBusquedaAsync(filtro);
        return View(filtro);
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(ViajeController_Details_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Details(int id)
    {
        /*PROTECTED REGION ID(ViajeController_Details_GET_body) ENABLED START*/
        var entity = await _viajeService.ReadOIDAsync(id);
        if (entity is null) return NotFound();

        // Cargar los mensajes del viaje.
        var mensajes = await _mensajeService.ReadFilterByViajeAsync(id);
        ViewBag.Mensajes = mensajes;

        // Identificar al usuario que ha iniciado sesión.
        int.TryParse(User.Identity?.Name, out var usuarioActualId);

        // Comprobar si puede solicitar una reserva.
        ViewBag.PuedeSolicitarReserva =
            usuarioActualId > 0 &&
            entity.Estado == EstadoViaje.Publicado &&
            entity.NumPlazasDisponibles > 0 &&
            entity.Conductor?.Id != usuarioActualId;

        return View(ViajeAssembler.ToViewModel(entity));
        /*PROTECTED REGION END*/
    
    }

[HttpGet]
    /*PROTECTED REGION ID(ViajeController_Create_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Create()
    {
    /*PROTECTED REGION ID(ViajeController_Create_GET_body) ENABLED START*/
        var ahora = DateTime.Now.AddHours(1);
        var model = new CarGo.Web.ViewModels.ViajeViewModel
        {
            FechaHoraSalida = new DateTime(ahora.Year, ahora.Month, ahora.Day, ahora.Hour, ahora.Minute, 0),
            NumPlazasDisponibles = 3,
            PrecioMoneda = EnumMoneda.EUR
        };

        if (!User.IsInRole("Admin") && int.TryParse(User.Identity?.Name, out var usuarioSesionId))
        {
            model.ConductorId = usuarioSesionId;
        }

        await LoadFormOptionsAsync(model);
        return View(model);
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(ViajeController_Create_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Create(CarGo.Web.ViewModels.ViajeViewModel model)
    {
    /*PROTECTED REGION ID(ViajeController_Create_POST_body) ENABLED START*/
        ModelState.Remove(nameof(model.LatitudActual)); // Campo fuera del contrato Create de Application.
        ModelState.Remove(nameof(model.LongitudActual)); // Campo fuera del contrato Create de Application.
        ModelState.Remove(nameof(model.FechaUltimaPosicion)); // Campo fuera del contrato Create de Application.

        if (!User.IsInRole("Admin"))
        {
            if (!int.TryParse(User.Identity?.Name, out var usuarioSesionId) || usuarioSesionId <= 0)
            {
                return Forbid();
            }
            model.ConductorId = usuarioSesionId;
        }

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var service = new ViajeService(unitOfWork);

        await LoadFormOptionsAsync(model, unitOfWork);
        if (model.ConductorId is int selectedConductor &&
            !model.ConductorOptions.Any(option => option.Value == Convert.ToString(selectedConductor, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError("ConductorId", "Selecciona un registro existente de Usuario.");
        if (model.ConductorId is null) ModelState.AddModelError("ConductorId", "Debes seleccionar una opción.");

        if (!ModelState.IsValid) return View(model);

        await unitOfWork.BeginTransactionAsync("MVC.Viaje.Create");
        try
        {
            var entity = await service.NewAsync(
                new Ubicacion { Ciudad = model.OrigenCiudad.Trim(), Direccion = model.OrigenDireccion.Trim(), Latitud = model.OrigenLatitud, Longitud = model.OrigenLongitud },
                new Ubicacion { Ciudad = model.DestinoCiudad.Trim(), Direccion = model.DestinoDireccion.Trim(), Latitud = model.DestinoLatitud, Longitud = model.DestinoLongitud },
                model.FechaHoraSalida,
                model.NumPlazasDisponibles,
                new Dinero { Moneda = model.PrecioMoneda, Cantidad = model.PrecioCantidad },
                model.PermiteMascotas,
                model.PermiteEquipaje,
                model.Estado,
                model.ConductorId.GetValueOrDefault());

            entity.Observaciones = string.IsNullOrWhiteSpace(model.Observaciones) ? null : model.Observaciones.Trim();
            entity.Conductor = model.ConductorId is int referenceConductor
                ? await unitOfWork.UsuarioRepository.ReadAsync(referenceConductor) ?? throw new InvalidOperationException("El registro seleccionado de Usuario ya no existe.") : null!;

            await service.ModifierViajeDefaultAsync(entity);

            await unitOfWork.CommitAsync();
            TempData["SuccessMessage"] = "Viaje publicado correctamente.";
        }
        catch (ModelException ex)
        {
            await unitOfWork.RollbackAsync();
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch (Exception error)
        {
            await unitOfWork.RollbackAsync();
            if (error is OperationCanceledException) throw;
            _logger.LogError(error, "Could not save the record and its lines.");
            ModelState.AddModelError(string.Empty, "No se ha podido guardar el viaje.");
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(ViajeController_Edit_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Edit(int id)
    {
    /*PROTECTED REGION ID(ViajeController_Edit_GET_body) ENABLED START*/
        var entity = await _viajeService.ReadOIDAsync(id);
        if (entity is null) return NotFound();

        if (!User.IsInRole("Admin"))
        {
            if (!int.TryParse(User.Identity?.Name, out var usuarioSesionId) || entity.Conductor?.Id != usuarioSesionId)
            {
                return Forbid();
            }
        }

        var model = ViajeAssembler.ToViewModel(entity);
        await LoadFormOptionsAsync(model);
        return View(model);
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(ViajeController_Edit_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Edit(int id, CarGo.Web.ViewModels.ViajeViewModel model)
    {
    /*PROTECTED REGION ID(ViajeController_Edit_POST_body) ENABLED START*/
        ModelState.Remove(nameof(model.LatitudActual)); // Campo fuera del contrato Edit de Application.
        ModelState.Remove(nameof(model.LongitudActual)); // Campo fuera del contrato Edit de Application.
        ModelState.Remove(nameof(model.FechaUltimaPosicion)); // Campo fuera del contrato Edit de Application.
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var service = new ViajeService(unitOfWork);
        var entity = await service.ReadOIDViajeDefaultAsync(id);
        if (entity is null) return NotFound();

        if (!User.IsInRole("Admin"))
        {
            if (!int.TryParse(User.Identity?.Name, out var usuarioSesionId) || entity.Conductor?.Id != usuarioSesionId)
            {
                return Forbid();
            }
            model.ConductorId = usuarioSesionId;
        }

        await LoadFormOptionsAsync(model, unitOfWork);
        if (model.ConductorId is int selectedConductor &&
            !model.ConductorOptions.Any(option => option.Value == Convert.ToString(selectedConductor, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError("ConductorId", "Selecciona un registro existente de Usuario.");
        if (model.ConductorId is null) ModelState.AddModelError("ConductorId", "Debes seleccionar una opción.");

        if (!ModelState.IsValid) return View(model);

        await unitOfWork.BeginTransactionAsync("MVC.Viaje.Edit");
        try
        {
            await service.ModifyAsync(
                id,
                new Ubicacion { Ciudad = model.OrigenCiudad.Trim(), Direccion = model.OrigenDireccion.Trim(), Latitud = model.OrigenLatitud, Longitud = model.OrigenLongitud },
                new Ubicacion { Ciudad = model.DestinoCiudad.Trim(), Direccion = model.DestinoDireccion.Trim(), Latitud = model.DestinoLatitud, Longitud = model.DestinoLongitud },
                model.FechaHoraSalida,
                model.NumPlazasDisponibles,
                new Dinero { Moneda = model.PrecioMoneda, Cantidad = model.PrecioCantidad },
                model.PermiteMascotas,
                model.PermiteEquipaje,
                model.Estado);

            entity.Observaciones = string.IsNullOrWhiteSpace(model.Observaciones) ? null : model.Observaciones.Trim();
            entity.Conductor = model.ConductorId is int referenceConductor
                ? await unitOfWork.UsuarioRepository.ReadAsync(referenceConductor) ?? throw new InvalidOperationException("El registro seleccionado de Usuario ya no existe.") : null!;

            await service.ModifierViajeDefaultAsync(entity);

            await unitOfWork.CommitAsync();
            TempData["SuccessMessage"] = "Viaje actualizado correctamente.";
        }
        catch (ModelException ex)
        {
            await unitOfWork.RollbackAsync();
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch (Exception error)
        {
            await unitOfWork.RollbackAsync();
            if (error is OperationCanceledException) throw;
            _logger.LogError(error, "Could not save the record and its lines.");
            ModelState.AddModelError(string.Empty, "No se ha podido actualizar el viaje.");
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(ViajeController_Delete_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Delete(int id)
    {
    /*PROTECTED REGION ID(ViajeController_Delete_GET_body) ENABLED START*/
        var entity = await _viajeService.ReadOIDAsync(id);
        if (entity is null) return NotFound();

        if (!User.IsInRole("Admin"))
        {
            if (!int.TryParse(User.Identity?.Name, out var usuarioSesionId) || entity.Conductor?.Id != usuarioSesionId)
            {
                return Forbid();
            }
        }

        return View(ViajeAssembler.ToViewModel(entity));
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(ViajeController_DeleteConfirmed_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
    /*PROTECTED REGION ID(ViajeController_DeleteConfirmed_POST_body) ENABLED START*/
        if (!ModelState.IsValid)
        {
            return View("Delete", new CarGo.Web.ViewModels.ViajeViewModel());
        }

        try
        {
            var entity = await _viajeService.ReadOIDAsync(id);
            if (entity is null)
            {
                return NotFound();
            }

            if (!User.IsInRole("Admin"))
            {
                if (!int.TryParse(User.Identity?.Name, out var usuarioSesionId) || entity.Conductor?.Id != usuarioSesionId)
                {
                    return Forbid();
                }
            }

            await _viajeService.DestroyAsync(id);
            TempData["SuccessMessage"] = "Viaje eliminado correctamente.";
        }
        catch (ModelException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting Viaje {Id}", id);
            TempData["ErrorMessage"] = "No se puede eliminar el viaje porque tiene reservas o registros asociados.";
        }

        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(ViajeController_AddPasajero_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> AddPasajero(int p_oid, IReadOnlyList<int> p_usuario_oids)
    {
    /*PROTECTED REGION ID(ViajeController_AddPasajero_POST_body) START*/
        if (!ModelState.IsValid) return BadRequest(ModelState);
        await _viajeService.AddPasajeroAsync(p_oid, p_usuario_oids);
        return NoContent();
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(ViajeController_RemovePasajero_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> RemovePasajero(int p_oid, IReadOnlyList<int> p_usuario_oids)
    {
    /*PROTECTED REGION ID(ViajeController_RemovePasajero_POST_body) START*/
        if (!ModelState.IsValid) return BadRequest(ModelState);
        await _viajeService.RemovePasajeroAsync(p_oid, p_usuario_oids);
        return NoContent();
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(ViajeController_ReadFilterByOrigenDestino_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> ReadFilterByOrigenDestino(string p_origen, string p_destino)
    {
    /*PROTECTED REGION ID(ViajeController_ReadFilterByOrigenDestino_GET_body) START*/
        var result = await _viajeService.ReadFilterByOrigenDestinoAsync(p_origen, p_destino);
        return Ok(result.Select(ViajeAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(ViajeController_ReadFilterByFechaYPlazas_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> ReadFilterByFechaYPlazas(DateTime p_desde, DateTime p_hasta, int p_plazasMinimas)
    {
    /*PROTECTED REGION ID(ViajeController_ReadFilterByFechaYPlazas_GET_body) START*/
        var result = await _viajeService.ReadFilterByFechaYPlazasAsync(p_desde, p_hasta, p_plazasMinimas);
        return Ok(result.Select(ViajeAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(ViajeController_ReadFilterByPrecio_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> ReadFilterByPrecio(double p_precioMinimo, double p_precioMaximo)
    {
    /*PROTECTED REGION ID(ViajeController_ReadFilterByPrecio_GET_body) START*/
        var result = await _viajeService.ReadFilterByPrecioAsync(p_precioMinimo, p_precioMaximo);
        return Ok(result.Select(ViajeAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(ViajeController_ReadFilterByPreferenciasYEstado_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> ReadFilterByPreferenciasYEstado(bool p_permiteMascotas, bool p_permiteEquipaje)
    {
    /*PROTECTED REGION ID(ViajeController_ReadFilterByPreferenciasYEstado_GET_body) START*/
        var result = await _viajeService.ReadFilterByPreferenciasYEstadoAsync(p_permiteMascotas, p_permiteEquipaje);
        return Ok(result.Select(ViajeAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(ViajeController_ReadFilterViajesDisponibles_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> ReadFilterViajesDisponibles(DateTime p_fechaMinima)
    {
    /*PROTECTED REGION ID(ViajeController_ReadFilterViajesDisponibles_GET_body) START*/
        var result = await _viajeService.ReadFilterViajesDisponiblesAsync(p_fechaMinima);
        return Ok(result.Select(ViajeAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(ViajeController_ReadFilterByConductorVerificado_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> ReadFilterByConductorVerificado()
    {
    /*PROTECTED REGION ID(ViajeController_ReadFilterByConductorVerificado_GET_body) START*/
        var result = await _viajeService.ReadFilterByConductorVerificadoAsync();
        return Ok(result.Select(ViajeAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    /*PROTECTED REGION ID(ViajeController_method_LoadFormOptionsAsync_CarGoWebViewModelsViajeViewModel) START*/
    private async Task LoadFormOptionsAsync(CarGo.Web.ViewModels.ViajeViewModel model)
    {
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        await LoadFormOptionsAsync(model, unitOfWork);
    }
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(ViajeController_method_LoadFormOptionsAsync_CarGoWebViewModelsViajeViewModel_CarGoApplicationAbstractionsIUnitOfWork) START*/
    private async Task LoadFormOptionsAsync(CarGo.Web.ViewModels.ViajeViewModel model, CarGo.Application.Abstractions.IUnitOfWork unitOfWork)
    {
        var options0 = (await unitOfWork.UsuarioRepository.ReadAllAsync()).Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem { Value = Convert.ToString(item.Id, System.Globalization.CultureInfo.InvariantCulture), Text = Convert.ToString(item.NombreCompleto, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty }).ToList();
        model.ConductorOptions = options0.Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
        {
            Value = item.Value,
            Text = item.Text
        }).ToList();
    }
    /*PROTECTED REGION END*/
}