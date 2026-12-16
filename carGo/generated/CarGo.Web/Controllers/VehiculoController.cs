// HARIA-WEB MVC managed controller
/*PROTECTED REGION ID(VehiculoController_usings) START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CarGo.Domain.Entities;
using CarGo.Application.Services;
using CarGo.Application.Exceptions;
using CarGo.Web.Assemblers;

using CarGo.Domain.Enums;
using CarGo.Domain.ValueObjects;
/*PROTECTED REGION END*/

namespace CarGo.Web.Controllers;

/*PROTECTED REGION ID(VehiculoController_class_attributes) ENABLED START*/
[Authorize]
/*PROTECTED REGION END*/
public partial class VehiculoController : Controller
{
    /*PROTECTED REGION ID(VehiculoController_dependencies) START*/
    private readonly VehiculoService _vehiculoService;
    private readonly ILogger<VehiculoController> _logger;
    private readonly CarGo.Application.Abstractions.IUnitOfWorkFactory _formUnitOfWorkFactory;
    public VehiculoController(VehiculoService vehiculoService, CarGo.Application.Abstractions.IUnitOfWorkFactory formUnitOfWorkFactory, ILogger<VehiculoController>? logger = null)
    {
        _vehiculoService = vehiculoService;

        _formUnitOfWorkFactory = formUnitOfWorkFactory;

        _logger = logger ?? global::Microsoft.Extensions.Logging.Abstractions.NullLogger<VehiculoController>.Instance;
    }
    /*PROTECTED REGION END*/

    [HttpGet]
    /*PROTECTED REGION ID(VehiculoController_Index_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Index()
    {
    /*PROTECTED REGION ID(VehiculoController_Index_GET_body) ENABLED START*/
        IEnumerable<Vehiculo> vehiculos = await _vehiculoService.ReadAllAsync();

        // Solo el Admin ve todos los vehículos; el resto, únicamente los suyos.
        if (!User.IsInRole("Admin"))
        {
            int.TryParse(User.Identity?.Name, out var usuarioId);
            vehiculos = vehiculos.Where(v => v.Propietario?.Id == usuarioId);
        }

        // El coche principal sale el primero, como en el mockup "Mis coches"
        return View(vehiculos
            .OrderByDescending(v => v.EsPrincipal)
            .ThenBy(v => v.MarcaModelo)
            .Select(VehiculoAssembler.ToViewModelConFicha)
            .ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(VehiculoController_Details_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Details(int id)
    {
    /*PROTECTED REGION ID(VehiculoController_Details_GET_body) ENABLED START*/
        var entity = await _vehiculoService.ReadOIDAsync(id);
        if (entity is null) return NotFound();

        int.TryParse(User.Identity?.Name, out var usuarioId);
        ViewData["EsMio"] = User.IsInRole("Admin") || entity.Propietario?.Id == usuarioId;
        return View(VehiculoAssembler.ToViewModelConFicha(entity));
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(VehiculoController_Create_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Create()
    {
    /*PROTECTED REGION ID(VehiculoController_Create_GET_body) ENABLED START*/
        var model = new CarGo.Web.ViewModels.VehiculoViewModel();
        if (!User.IsInRole("Admin") && int.TryParse(User.Identity?.Name, out var usuarioId))
        {
            model.PropietarioId = usuarioId;
        }
        await LoadFormOptionsAsync(model);
        return View(model);
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(VehiculoController_Create_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Create(CarGo.Web.ViewModels.VehiculoViewModel model)
    {
    /*PROTECTED REGION ID(VehiculoController_Create_POST_body) ENABLED START*/
        // Si no es Admin, forzar siempre el propietario desde la cookie de sesión
        if (!User.IsInRole("Admin"))
        {
            if (!int.TryParse(User.Identity?.Name, out var usuarioSesionId)) return Forbid();
            model.PropietarioId = usuarioSesionId;
        }

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var service = new VehiculoService(unitOfWork);

        await LoadFormOptionsAsync(model, unitOfWork);
        if (model.PropietarioId is int selectedPropietario &&
            !model.PropietarioOptions.Any(option => option.Value == Convert.ToString(selectedPropietario, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError("PropietarioId", "Selecciona un registro existente de Usuario.");
        if (model.PropietarioId is null) ModelState.AddModelError("PropietarioId", "Debes seleccionar una opción.");
        await ComprobarMatriculaRepetidaAsync(service, model.Matricula, null);

        if (!ModelState.IsValid) return View(model);

        await unitOfWork.BeginTransactionAsync("MVC.Vehiculo.Create");
        try
        {
            model.MarcaModelo = model.MarcaModelo.Trim();
            model.Matricula = VehiculoService.NormalizarMatricula(model.Matricula);
            model.InformacionAdicional = string.IsNullOrWhiteSpace(model.InformacionAdicional)
                ? null
                : model.InformacionAdicional.Trim();

            // EsPrincipal empieza en false: si toca, MarcarPrincipalAsync lo marca más abajo (y desmarca los demás)
            var entity = await service.NewAsync(model.MarcaModelo, model.Matricula, model.InformacionAdicional!, model.AceptaViajesLargos, false, model.PropietarioId.GetValueOrDefault());
            entity.Propietario = model.PropietarioId is int referencePropietario
                ? await unitOfWork.UsuarioRepository.ReadAsync(referencePropietario) ?? throw new InvalidOperationException("El registro seleccionado de Usuario ya no existe.") : null!;

            await service.ModifierVehiculoDefaultAsync(entity);

            // Ficha técnica (plazas, maletas, año, km, revisión, reparaciones...)
            await GuardarFichaAsync(service, entity.Id, model);

            // Si es su primer coche, o lo pide, pasa a ser el principal
            var propietarioId = model.PropietarioId.GetValueOrDefault();
            var tieneOtros = (await service.ReadAllAsync()).Any(v => v.Propietario?.Id == propietarioId && v.Id != entity.Id);
            if (model.EsPrincipal || !tieneOtros)
                await service.MarcarPrincipalAsync(entity.Id, propietarioId);

            await unitOfWork.CommitAsync();
            model.Id = entity.Id;
            TempData["SuccessMessage"] = "Vehículo registrado correctamente.";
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
            ModelState.AddModelError(string.Empty, "No se ha podido guardar el vehículo.");
            return View(model);
        }

        // La foto se guarda cuando el coche ya existe (necesita su Id)
        if (model.Foto is { Length: > 0 })
        {
            var errorFoto = await GuardarFotoAsync(model.Id, model.Foto);
            if (errorFoto != null) TempData["ErrorMessage"] = $"El vehículo se ha guardado, pero la foto no: {errorFoto}";
        }

        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(VehiculoController_Edit_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Edit(int id)
    {
    /*PROTECTED REGION ID(VehiculoController_Edit_GET_body) ENABLED START*/
        var entity = await _vehiculoService.ReadOIDAsync(id);
        if (entity is null) return NotFound();

        if (!User.IsInRole("Admin"))
        {
            int.TryParse(User.Identity?.Name, out var usuarioId);
            if (entity.Propietario?.Id != usuarioId) return Forbid();
        }

        var model = VehiculoAssembler.ToViewModelConFicha(entity);
        model.Matricula = VehiculoService.FormatearMatricula(model.Matricula); // "1234 BCD", más fácil de leer
        await LoadFormOptionsAsync(model);
        return View(model);
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(VehiculoController_Edit_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Edit(int id, CarGo.Web.ViewModels.VehiculoViewModel model)
    {
    /*PROTECTED REGION ID(VehiculoController_Edit_POST_body) ENABLED START*/
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var service = new VehiculoService(unitOfWork);
        var entity = await service.ReadOIDVehiculoDefaultAsync(id);
        if (entity is null) return NotFound();

        if (!User.IsInRole("Admin"))
        {
            if (!int.TryParse(User.Identity?.Name, out var usuarioSesionId) || entity.Propietario?.Id != usuarioSesionId)
                return Forbid();
            model.PropietarioId = usuarioSesionId;
        }

        await LoadFormOptionsAsync(model, unitOfWork);
        if (model.PropietarioId is int selectedPropietario &&
            !model.PropietarioOptions.Any(option => option.Value == Convert.ToString(selectedPropietario, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError("PropietarioId", "Selecciona un registro existente de Usuario.");
        if (model.PropietarioId is null) ModelState.AddModelError("PropietarioId", "Debes seleccionar una opción.");

        model.FotoUrl = entity.Foto;
        await ComprobarMatriculaRepetidaAsync(service, model.Matricula, id);
        if (!ModelState.IsValid) return View(model);

        await unitOfWork.BeginTransactionAsync("MVC.Vehiculo.Edit");
        try
        {
            model.MarcaModelo = model.MarcaModelo.Trim();
            model.Matricula = VehiculoService.NormalizarMatricula(model.Matricula);

            // Si cambia la matrícula, el comprobante antiguo ya no sirve: hay que subir otro
            var matriculaAnterior = entity.Matricula;

            // EsPrincipal se deja como estaba: si se pide, MarcarPrincipalAsync lo cambia más abajo
            await service.ModifyAsync(id, model.MarcaModelo, model.Matricula, model.AceptaViajesLargos, entity.EsPrincipal);
            entity.Propietario = model.PropietarioId is int referencePropietario
                ? await unitOfWork.UsuarioRepository.ReadAsync(referencePropietario) ?? throw new InvalidOperationException("El registro seleccionado de Usuario ya no existe.") : null!;
            entity.InformacionAdicional = string.IsNullOrWhiteSpace(model.InformacionAdicional)
                ? null
                : model.InformacionAdicional.Trim();
            if (!string.Equals(matriculaAnterior, model.Matricula, StringComparison.OrdinalIgnoreCase)
                && entity.ComprobanteMatricula != null)
            {
                entity.ComprobanteMatricula = null;
                entity.FechaSubidaComprobante = null;
                entity.FechaVerificacionComprobante = null;
                entity.MotivoRechazoComprobante = null;
                TempData["ErrorMessage"] = "Has cambiado la matrícula: sube otra vez el comprobante para volver a verificarla.";
            }

            await service.ModifierVehiculoDefaultAsync(entity);

            await GuardarFichaAsync(service, id, model);
            if (model.EsPrincipal && !entity.EsPrincipal)
                await service.MarcarPrincipalAsync(id, entity.Propietario.Id);

            await unitOfWork.CommitAsync();
            TempData["SuccessMessage"] = "Vehículo actualizado correctamente.";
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
            ModelState.AddModelError(string.Empty, "No se ha podido actualizar el vehículo.");
            return View(model);
        }

        if (model.Foto is { Length: > 0 })
        {
            var errorFoto = await GuardarFotoAsync(id, model.Foto);
            if (errorFoto != null) TempData["ErrorMessage"] = $"Los datos se han guardado, pero la foto no: {errorFoto}";
        }

        return RedirectToAction(nameof(Details), new { id });
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(VehiculoController_Delete_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Delete(int id)
    {
    /*PROTECTED REGION ID(VehiculoController_Delete_GET_body) ENABLED START*/
        var entity = await _vehiculoService.ReadOIDAsync(id);
        if (entity is null) return NotFound();

        if (!User.IsInRole("Admin"))
        {
            int.TryParse(User.Identity?.Name, out var usuarioId);
            if (entity.Propietario?.Id != usuarioId) return Forbid();
        }

        return View(VehiculoAssembler.ToViewModelConFicha(entity));
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(VehiculoController_DeleteConfirmed_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
    /*PROTECTED REGION ID(VehiculoController_DeleteConfirmed_POST_body) ENABLED START*/
        if (!ModelState.IsValid) return View("Delete", new CarGo.Web.ViewModels.VehiculoViewModel());
        try
        {
            var entity = await _vehiculoService.ReadOIDAsync(id);
            if (entity is null) return NotFound();

            if (!User.IsInRole("Admin"))
            {
                if (!int.TryParse(User.Identity?.Name, out var usuarioSesionId) || entity.Propietario?.Id != usuarioSesionId)
                    return Forbid();
            }

            await _vehiculoService.DestroyAsync(id);
            TempData["SuccessMessage"] = "Vehículo eliminado correctamente.";
        }
        catch (ModelException ex)
        {
            TempData["ErrorMessage"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error deleting Vehiculo {Id}", id);
            TempData["ErrorMessage"] = "No se puede eliminar el vehículo porque tiene viajes asociados.";
        }
        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    /*PROTECTED REGION ID(VehiculoController_method_LoadFormOptionsAsync_CarGoWebViewModelsVehiculoViewModel) START*/
    private async Task LoadFormOptionsAsync(CarGo.Web.ViewModels.VehiculoViewModel model)
    {
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        await LoadFormOptionsAsync(model, unitOfWork);
    }
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(VehiculoController_method_LoadFormOptionsAsync_CarGoWebViewModelsVehiculoViewModel_CarGoApplicationAbstractionsIUnitOfWork) START*/
    private async Task LoadFormOptionsAsync(CarGo.Web.ViewModels.VehiculoViewModel model, CarGo.Application.Abstractions.IUnitOfWork unitOfWork)
    {
        var options0 = (await unitOfWork.UsuarioRepository.ReadAllAsync()).Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem { Value = Convert.ToString(item.Id, System.Globalization.CultureInfo.InvariantCulture), Text = Convert.ToString(item.NombreCompleto, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty }).ToList();
        model.PropietarioOptions = options0.Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
        {
            Value = item.Value,
            Text = item.Text
        }).ToList();
    }
    /*PROTECTED REGION END*/
}