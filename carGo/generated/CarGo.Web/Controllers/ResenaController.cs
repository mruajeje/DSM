// HARIA-WEB MVC managed controller
/*PROTECTED REGION ID(ResenaController_usings) START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CarGo.Domain.Entities;
using CarGo.Application.Services;
using CarGo.Web.Assemblers;

using CarGo.Domain.Enums;
using CarGo.Domain.ValueObjects;
/*PROTECTED REGION END*/

namespace CarGo.Web.Controllers;

/*PROTECTED REGION ID(ResenaController_class_attributes) ENABLED START*/
[Authorize]
/*PROTECTED REGION END*/
public partial class ResenaController : Controller
{
    /*PROTECTED REGION ID(ResenaController_dependencies) START*/
    private readonly ResenaService _resenaService;
    private readonly ILogger<ResenaController> _logger;
    private readonly CarGo.Application.Abstractions.IUnitOfWorkFactory _formUnitOfWorkFactory;
    public ResenaController(ResenaService resenaService, CarGo.Application.Abstractions.IUnitOfWorkFactory formUnitOfWorkFactory, ILogger<ResenaController>? logger = null)
    {
        _resenaService = resenaService;

        _formUnitOfWorkFactory = formUnitOfWorkFactory;

        _logger = logger ?? global::Microsoft.Extensions.Logging.Abstractions.NullLogger<ResenaController>.Instance;
    }
    /*PROTECTED REGION END*/
    [HttpGet]
    /*PROTECTED REGION ID(ResenaController_Index_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Index()
    {
    /*PROTECTED REGION ID(ResenaController_Index_GET_body) ENABLED START*/

        // Admin ve todas; el resto, las aceptadas y las suyas
        var usuarioActual = UsuarioActualId();
        var modelos = (await _resenaService.ReadAllAsync()).Select(ResenaAssembler.ToViewModel);
        if (!User.IsInRole("Admin"))
        {
            modelos = modelos.Where(r => r.Estado == EstadoResena.Aceptada || (usuarioActual.HasValue && r.AutorId == usuarioActual));
        }
        return View(modelos.ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(ResenaController_Details_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Details(int id)
    {
    /*PROTECTED REGION ID(ResenaController_Details_GET_body) ENABLED START*/

        var entity = await _resenaService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        var model = ResenaAssembler.ToViewModel(entity);
        if (!(User.IsInRole("Admin") || model.Estado == EstadoResena.Aceptada || model.AutorId == UsuarioActualId())) return Forbid();
        return View(model);
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(ResenaController_Create_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Create()
    {
    /*PROTECTED REGION ID(ResenaController_Create_GET_body) ENABLED START*/

        var model = new CarGo.Web.ViewModels.ResenaViewModel();

        // Solo se ofrecen los viajes que el usuario ha hecho; si viene ?viajeId=... (desde
        // "Mis viajes" o el detalle del viaje) ese viaje sale ya elegido.
        await LoadFormOptionsAsync(model);
        if (int.TryParse(Request.Query["viajeId"], out var viajePedido) &&
            model.ViajeOptions.Any(o => o.Value == Convert.ToString(viajePedido, System.Globalization.CultureInfo.InvariantCulture)))
        {
            model.ViajeId = viajePedido;
        }
        else if (model.ViajeOptions.Count == 1 && int.TryParse(model.ViajeOptions[0].Value, out var unico))
        {
            model.ViajeId = unico;
        }
        return View(model);
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(ResenaController_Create_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Create(CarGo.Web.ViewModels.ResenaViewModel model)
    {
    /*PROTECTED REGION ID(ResenaController_Create_POST_body) ENABLED START*/

        // Autor, estado y fecha los decide el servidor, no el formulario
        var usuarioActual = UsuarioActualId();
        if (usuarioActual is null) return Forbid();
        model.AutorId = usuarioActual;
        model.Estado = EstadoResena.Pendiente;
        model.FechaCreacion = DateTime.Now;
        ModelState.Remove(nameof(model.AutorId));
        ModelState.Remove(nameof(model.Estado));
        ModelState.Remove(nameof(model.FechaCreacion));

        ModelState.Remove(nameof(model.MotivoModeracion)); // Campo fuera del contrato Create de Application.
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var service = new ResenaService(unitOfWork);



        await LoadFormOptionsAsync(model, unitOfWork);
        if (model.ViajeId is int selectedViaje &&
            !model.ViajeOptions.Any(option => option.Value == Convert.ToString(selectedViaje, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError("ViajeId", "Selecciona un registro existente de Viaje.");
        if (model.ViajeId is null) ModelState.AddModelError("ViajeId", "Debes seleccionar una opción.");
        if (model.AutorId is int selectedAutor &&
            !model.AutorOptions.Any(option => option.Value == Convert.ToString(selectedAutor, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError("AutorId", "Selecciona un registro existente de Usuario.");
        if (model.AutorId is null) ModelState.AddModelError("AutorId", "Debes seleccionar una opción.");


        if (!ModelState.IsValid) return View(model);

        await unitOfWork.BeginTransactionAsync("MVC.Resena.Create");
        try
        {

            var entity = await service.NewAsync(model.Puntuacion, model.Comentario, model.FechaCreacion, model.Estado, model.ViajeId.GetValueOrDefault(), model.AutorId.GetValueOrDefault());
            entity.Viaje = model.ViajeId is int referenceViaje
                ? await unitOfWork.ViajeRepository.ReadAsync(referenceViaje) ?? throw new InvalidOperationException("El registro seleccionado de Viaje ya no existe.") : null!;
            entity.Autor = model.AutorId is int referenceAutor
                ? await unitOfWork.UsuarioRepository.ReadAsync(referenceAutor) ?? throw new InvalidOperationException("El registro seleccionado de Usuario ya no existe.") : null!;

            await service.ModifierResenaDefaultAsync(entity);

            await unitOfWork.CommitAsync();
        }
        catch (Exception error)
        {
            await unitOfWork.RollbackAsync();
            if (error is OperationCanceledException) throw;
            _logger.LogError(error, "Could not save the record and its lines.");
            ModelState.AddModelError(string.Empty, "No se han podido guardar el registro y sus líneas.");
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(ResenaController_Edit_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Edit(int id)
    {
    /*PROTECTED REGION ID(ResenaController_Edit_GET_body) ENABLED START*/

        var entity = await _resenaService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        var model = ResenaAssembler.ToViewModel(entity);
        if (!EsAdminOAutor(model.AutorId)) return Forbid();
        await LoadFormOptionsAsync(model);
        return View(model);
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(ResenaController_Edit_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Edit(int id, CarGo.Web.ViewModels.ResenaViewModel model)
    {
    /*PROTECTED REGION ID(ResenaController_Edit_POST_body) ENABLED START*/

        ModelState.Remove(nameof(model.Comentario)); // Campo fuera del contrato Edit de Application.
        ModelState.Remove(nameof(model.MotivoModeracion)); // Campo fuera del contrato Edit de Application.
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var service = new ResenaService(unitOfWork);
        var entity = await service.ReadOIDResenaDefaultAsync(id);
        if (entity is null) return NotFound();

        // Solo el autor o un admin; y autor, estado y fecha se conservan siempre
        var autorGuardado = ResenaAssembler.ToViewModel(entity).AutorId;
        if (!EsAdminOAutor(autorGuardado)) return Forbid();
        model.AutorId = autorGuardado;
        model.Estado = entity.Estado;
        model.FechaCreacion = entity.FechaCreacion;
        ModelState.Remove(nameof(model.AutorId));
        ModelState.Remove(nameof(model.Estado));
        ModelState.Remove(nameof(model.FechaCreacion));

        await LoadFormOptionsAsync(model, unitOfWork);
        if (model.ViajeId is int selectedViaje &&
            !model.ViajeOptions.Any(option => option.Value == Convert.ToString(selectedViaje, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError("ViajeId", "Selecciona un registro existente de Viaje.");
        if (model.ViajeId is null) ModelState.AddModelError("ViajeId", "Debes seleccionar una opción.");
        if (model.AutorId is int selectedAutor &&
            !model.AutorOptions.Any(option => option.Value == Convert.ToString(selectedAutor, System.Globalization.CultureInfo.InvariantCulture)))
            ModelState.AddModelError("AutorId", "Selecciona un registro existente de Usuario.");
        if (model.AutorId is null) ModelState.AddModelError("AutorId", "Debes seleccionar una opción.");


        if (!ModelState.IsValid) return View(model);

        await unitOfWork.BeginTransactionAsync("MVC.Resena.Edit");
        try
        {

            await service.ModifyAsync(id, model.Puntuacion, model.FechaCreacion, model.Estado);
            entity.Viaje = model.ViajeId is int referenceViaje
                ? await unitOfWork.ViajeRepository.ReadAsync(referenceViaje) ?? throw new InvalidOperationException("El registro seleccionado de Viaje ya no existe.") : null!;
            entity.Autor = model.AutorId is int referenceAutor
                ? await unitOfWork.UsuarioRepository.ReadAsync(referenceAutor) ?? throw new InvalidOperationException("El registro seleccionado de Usuario ya no existe.") : null!;

            await service.ModifierResenaDefaultAsync(entity);

            await unitOfWork.CommitAsync();
        }
        catch (Exception error)
        {
            await unitOfWork.RollbackAsync();
            if (error is OperationCanceledException) throw;
            _logger.LogError(error, "Could not save the record and its lines.");
            ModelState.AddModelError(string.Empty, "No se han podido guardar el registro y sus líneas.");
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(ResenaController_Delete_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Delete(int id)
    {
    /*PROTECTED REGION ID(ResenaController_Delete_GET_body) ENABLED START*/

        var entity = await _resenaService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        var model = ResenaAssembler.ToViewModel(entity);
        if (!EsAdminOAutor(model.AutorId)) return Forbid();
        return View(model);
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(ResenaController_DeleteConfirmed_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
    /*PROTECTED REGION ID(ResenaController_DeleteConfirmed_POST_body) ENABLED START*/

        var entity = await _resenaService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        if (!EsAdminOAutor(ResenaAssembler.ToViewModel(entity).AutorId)) return Forbid();

        if (!ModelState.IsValid) return View("Delete", new CarGo.Web.ViewModels.ResenaViewModel());
        await _resenaService.DestroyAsync(id);
        TempData["Exito"] = "Reseña eliminada correctamente.";
        // Desde el panel de moderación se vuelve al panel; desde el resto, a Mis reseñas
        if (string.Equals(Request.Form["returnTo"], "Gestionar", StringComparison.OrdinalIgnoreCase))
            return RedirectToAction("Gestionar");
        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    /*PROTECTED REGION ID(ResenaController_method_LoadFormOptionsAsync_CarGoWebViewModelsResenaViewModel) START*/
    private async Task LoadFormOptionsAsync(CarGo.Web.ViewModels.ResenaViewModel model)
    {
        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        await LoadFormOptionsAsync(model, unitOfWork);
    }
    /*PROTECTED REGION END*/

    /*PROTECTED REGION ID(ResenaController_method_LoadFormOptionsAsync_CarGoWebViewModelsResenaViewModel_CarGoApplicationAbstractionsIUnitOfWork) ENABLED START*/
    private async Task LoadFormOptionsAsync(CarGo.Web.ViewModels.ResenaViewModel model, CarGo.Application.Abstractions.IUnitOfWork unitOfWork)
    {
        // Viajes que se pueden valorar: los finalizados en los que el usuario fue pasajero
        // con la reserva aceptada y que todavía no ha valorado. El admin puede elegir cualquiera.
        var yo = UsuarioActualId();
        IEnumerable<Viaje> viajes;
        if (User.IsInRole("Admin"))
        {
            viajes = await unitOfWork.ViajeRepository.ReadAllAsync();
        }
        else
        {
            var yaValorados = (await unitOfWork.ResenaRepository.ReadAllAsync())
                .Where(r => r.Autor?.Id == yo && r.Viaje != null)
                .Select(r => r.Viaje.Id)
                .ToHashSet();
            viajes = (await unitOfWork.ReservaRepository.ReadAllAsync())
                .Where(r => r.Pasajero?.Id == yo
                            && r.Estado == EstadoReserva.Aceptada
                            && r.Viaje != null
                            && r.Viaje.Estado == EstadoViaje.Finalizado
                            && (!yaValorados.Contains(r.Viaje.Id) || r.Viaje.Id == model.ViajeId))
                .Select(r => r.Viaje)
                .GroupBy(v => v.Id).Select(g => g.First())
                .OrderByDescending(v => v.FechaHoraSalida)
                .ToList();
        }

        model.ViajeOptions = viajes.Select(item =>
        {
            var origen = item.Origen?.Ciudad ?? "Origen";
            var destino = item.Destino?.Ciudad ?? "Destino";
            var fecha = item.FechaHoraSalida.ToString("dd/MM/yyyy HH:mm");
            var conductor = item.Conductor?.NombreCompleto;
            var con = string.IsNullOrWhiteSpace(conductor) ? "" : $" · con {conductor}";

            return new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
            {
                Value = Convert.ToString(item.Id, System.Globalization.CultureInfo.InvariantCulture),
                Text = $"{origen} → {destino} · {fecha}{con}"
            };
        }).ToList();

        var options1 = (await unitOfWork.UsuarioRepository.ReadAllAsync()).Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem { Value = Convert.ToString(item.Id, System.Globalization.CultureInfo.InvariantCulture), Text = Convert.ToString(item.NombreCompleto, System.Globalization.CultureInfo.InvariantCulture) ?? string.Empty }).ToList();
        model.AutorOptions = options1.Select(item => new Microsoft.AspNetCore.Mvc.Rendering.SelectListItem
        {
            Value = item.Value,
            Text = item.Text
        }).ToList();
    }
    /*PROTECTED REGION END*/

}