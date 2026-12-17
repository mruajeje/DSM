// HARIA-WEB MVC managed controller
/*PROTECTED REGION ID(UsuarioController_usings) ENABLED START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using CarGo.Domain.Entities;
using CarGo.Application.Services;
using CarGo.Application.Abstractions;
using CarGo.Web.Assemblers;
using CarGo.Web.Utils.Security;

using CarGo.Domain.Enums;
using CarGo.Domain.ValueObjects;
/*PROTECTED REGION END*/

namespace CarGo.Web.Controllers;

/*PROTECTED REGION ID(UsuarioController_class_attributes) ENABLED START*/
[Authorize]
/*PROTECTED REGION END*/
public partial class UsuarioController : Controller
{
    /*PROTECTED REGION ID(UsuarioController_dependencies) ENABLED START*/
    private readonly UsuarioService _usuarioService;
    private readonly ILogger<UsuarioController> _logger;
    public UsuarioController(UsuarioService usuarioService, ILogger<UsuarioController>? logger = null)
    {
        _usuarioService = usuarioService;
        _logger = logger ?? global::Microsoft.Extensions.Logging.Abstractions.NullLogger<UsuarioController>.Instance;
    }
    /*PROTECTED REGION END*/
    [HttpGet]
    /*PROTECTED REGION ID(UsuarioController_Index_GET_attributes) ENABLED START*/
    [Authorize(Roles = "Admin")]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Index()
    {
    /*PROTECTED REGION ID(UsuarioController_Index_GET_body) START*/

        var entities = await _usuarioService.ReadAllAsync();
        return View(entities.Select(UsuarioAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(UsuarioController_Details_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Details(int id)
    {
    /*PROTECTED REGION ID(UsuarioController_Details_GET_body) ENABLED START*/

        // Solo el propio usuario o un admin pueden ver un perfil
        if (!(User.IsInRole("Admin") || (int.TryParse(User.Identity?.Name, out var me) && me == id))) return Forbid();

        var entity = await _usuarioService.ReadOIDAsync(id);
        if (entity is null) return NotFound();

        // Valoración media como conductor: se recalcula en cada visita, así que cambia con cada reseña nueva
        if (HttpContext.RequestServices.GetService(typeof(ResenaService)) is ResenaService resenaService)
        {
            var resenas = (await resenaService.ReadAllAsync()).ToList();
            ViewData["Valoracion"] = CarGo.Web.ViewModels.PantallasMovilHelper.ValoracionConductor(resenas, id);
            ViewData["NumResenas"] = resenas.Count(r => r.Viaje?.Conductor?.Id == id
                && r.Autor?.Id != id
                && r.Estado != EstadoResena.Rechazada
                && r.Estado != EstadoResena.Oculta);
        }
        return View(UsuarioAssembler.ToViewModel(entity));
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(UsuarioController_Create_GET_attributes) ENABLED START*/
    [Authorize(Roles = "Admin")]
    /*PROTECTED REGION END*/
    public IActionResult Create()
    {
    /*PROTECTED REGION ID(UsuarioController_Create_GET_body) START*/

        return View(new CarGo.Web.ViewModels.UsuarioViewModel());
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(UsuarioController_Create_POST_attributes) ENABLED START*/
    [Authorize(Roles = "Admin")]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Create(CarGo.Web.ViewModels.UsuarioViewModel model)
    {
    /*PROTECTED REGION ID(UsuarioController_Create_POST_body) ENABLED START*/

        ModelState.Remove(nameof(model.Telefono)); // Campo fuera del contrato Create de Application.
        ModelState.Remove(nameof(model.Dni)); // Campo fuera del contrato Create de Application.
        if (string.IsNullOrEmpty(model.Password)) ModelState.AddModelError(nameof(model.Password), "Debes indicar una contraseña.");
        if (!ModelState.IsValid) return View(model);

        try
        {
            await _usuarioService.NewAsync(model.NombreCompleto, model.Email, model.Password!, model.EsAdmin, model.EstadoVerificacion, string.Empty);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            _logger.LogError(error, "Could not create the record.");
            ModelState.AddModelError(string.Empty, "No se ha podido guardar el registro. Inténtalo de nuevo.");
            return View(model);
        }

        return RedirectToAction(nameof(Index));
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(UsuarioController_Register_GET_attributes) START*/
    [AllowAnonymous]
    /*PROTECTED REGION END*/
    public IActionResult Register()
    {
    /*PROTECTED REGION ID(UsuarioController_Register_GET_body) START*/

        return View(new CarGo.Web.ViewModels.UsuarioViewModel());
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(UsuarioController_Register_POST_attributes) START*/
    [AllowAnonymous]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Register(CarGo.Web.ViewModels.UsuarioViewModel model, string? ConfirmPassword)
    {
    /*PROTECTED REGION ID(UsuarioController_Register_POST_body) ENABLED START*/

        // Una cuenta nueva nunca es admin ni está verificada, diga lo que diga el formulario
        model.EsAdmin = false;
        model.EstadoVerificacion = EstadoVerificacion.Pendiente;

        // El formulario no envía estos campos: se descartan sus errores de validación
        ModelState.Remove(nameof(model.Id));
        ModelState.Remove(nameof(model.EsAdmin));
        ModelState.Remove(nameof(model.EstadoVerificacion));
        ModelState.Remove(nameof(model.Telefono));
        ModelState.Remove(nameof(model.Dni));
        ModelState.Remove(nameof(model.Foto));

        if (string.IsNullOrWhiteSpace(model.Password))
        {
            ModelState.AddModelError(nameof(model.Password), "Debes indicar una contraseña.");
        }
        else if (!string.IsNullOrEmpty(ConfirmPassword) && model.Password != ConfirmPassword)
        {
            ModelState.AddModelError(nameof(model.Password), "Las contraseñas no coinciden.");
        }

        // Coche opcional del registro: si se rellena, hacen falta la marca y una matrícula válida
        var cocheMarca = Request.Form["MarcaModelo"].ToString().Trim();
        var cocheMatricula = Request.Form["Matricula"].ToString().Trim();
        var cocheInfo = Request.Form["InfoAdicional"].ToString().Trim();
        var quiereCoche = cocheMarca.Length > 0 || cocheMatricula.Length > 0;
        if (quiereCoche)
        {
            if (cocheMarca.Length == 0)
                ModelState.AddModelError(string.Empty, "Para añadir tu coche indica también la marca y el modelo.");
            else if (!VehiculoService.EsMatriculaValida(cocheMatricula))
                ModelState.AddModelError(string.Empty, "La matrícula del coche debe tener 4 números y 3 consonantes (ej. 1234 BCD).");
        }

        if (!ModelState.IsValid)
        {
            return View(model);
        }

        Usuario createdUser;
        try
        {
            createdUser = await _usuarioService.NewAsync(
                model.NombreCompleto.Trim(),
                model.Email.Trim(),
                model.Password!,
                model.EsAdmin,
                model.EstadoVerificacion,
                string.Empty);
        }
        catch (CarGo.Application.Exceptions.ModelException ex)
        {
            ModelState.AddModelError(string.Empty, ex.Message);
            return View(model);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            _logger.LogError(error, "Could not create the record.");
            ModelState.AddModelError(string.Empty, "No se ha podido guardar el registro: " + error.Message);
            return View(model);
        }

        // Si ha rellenado su coche, se guarda ya: así entra directamente con el rol de conductor
        if (quiereCoche)
        {
            try
            {
                var cocheFactory = (IUnitOfWorkFactory)HttpContext.RequestServices.GetService(typeof(IUnitOfWorkFactory))!;
                await using var cocheUow = cocheFactory.Create();
                var vehiculoService = new VehiculoService(cocheUow);
                var matriculaNormal = VehiculoService.NormalizarMatricula(cocheMatricula);
                var repetida = (await vehiculoService.ReadAllAsync())
                    .Any(v => VehiculoService.NormalizarMatricula(v.Matricula) == matriculaNormal);
                if (repetida)
                {
                    TempData["Error"] = "Tu cuenta se ha creado, pero ya hay un coche registrado con esa matrícula. Puedes añadir el tuyo desde Mis coches.";
                }
                else
                {
                    var coche = await vehiculoService.NewAsync(cocheMarca, matriculaNormal, cocheInfo.Length == 0 ? null! : cocheInfo, false, true, createdUser.Id);
                    createdUser.Vehiculos.Add(coche);
                }
            }
            catch (Exception error) when (error is not OperationCanceledException)
            {
                _logger.LogError(error, "La cuenta se ha creado, pero no se ha podido guardar el coche.");
                TempData["Error"] = "Tu cuenta se ha creado, pero no se ha podido guardar el coche. Puedes añadirlo desde Mis coches.";
            }
        }

        try
        {
            await HariaWebAuthentication.SignInAsync(HttpContext, "Usuario", createdUser.Id, createdUser);
            HttpContext.Session.SetUser(UsuarioAssembler.ToViewModel(createdUser));
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            _logger.LogError(error, "La cuenta se ha creado, pero no se ha podido iniciar la sesión.");
            ModelState.AddModelError(string.Empty, "Tu cuenta ya está creada. Inicia sesión desde la página de acceso.");
            return View(model);
        }

        return RedirectToAction("Index", "Home");
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(UsuarioController_Edit_GET_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Edit(int id)
    {
    /*PROTECTED REGION ID(UsuarioController_Edit_GET_body) ENABLED START*/

        if (!(User.IsInRole("Admin") || (int.TryParse(User.Identity?.Name, out var me) && me == id))) return Forbid();

        var entity = await _usuarioService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        return View(UsuarioAssembler.ToViewModel(entity));
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(UsuarioController_Edit_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Edit(int id, CarGo.Web.ViewModels.UsuarioViewModel model)
    {
    /*PROTECTED REGION ID(UsuarioController_Edit_POST_body) ENABLED START*/

        var esAdminLogueado = User.IsInRole("Admin");
        if (!(esAdminLogueado || (int.TryParse(User.Identity?.Name, out var me) && me == id))) return Forbid();

        // Un usuario normal no envía EsAdmin ni EstadoVerificacion: se descartan sus errores de validación
        if (!esAdminLogueado)
        {
            ModelState.Remove(nameof(model.EsAdmin));
            ModelState.Remove(nameof(model.EstadoVerificacion));
        }

        ModelState.Remove(nameof(model.Telefono));
        ModelState.Remove(nameof(model.Dni));
        ModelState.Remove(nameof(model.Foto));
        ModelState.Remove(nameof(model.Password));

        if (!ModelState.IsValid) return View(model);

        var stored = await _usuarioService.ReadOIDAsync(id);
        if (stored is null) return NotFound();

        // Solo un admin puede cambiar el rol de admin y el estado de verificación
        var esAdmin = esAdminLogueado ? model.EsAdmin : stored.EsAdmin;
        var estado = esAdminLogueado ? model.EstadoVerificacion : stored.EstadoVerificacion;

        try
        {
            // Contraseña opcional: si viene vacía se conserva la actual
            await _usuarioService.ModifyAsync(
                id,
                model.NombreCompleto.Trim(),
                model.Email.Trim(),
                string.IsNullOrWhiteSpace(model.Password) ? stored.Password : model.Password,
                esAdmin,
                estado,
                stored.Foto ?? string.Empty);

            // Actualizamos el teléfono mediante IUnitOfWorkFactory
            if (HttpContext.RequestServices.GetService(typeof(IUnitOfWorkFactory)) is IUnitOfWorkFactory uowFactory)
            {
                await using var uow = uowFactory.Create();
                var updated = (await uow.UsuarioRepository.ReadAllAsync()).FirstOrDefault(u => u.Id == id);
                if (updated is not null)
                {
                    updated.Telefono = string.IsNullOrWhiteSpace(model.Telefono) ? null : model.Telefono.Trim();
                    await uow.UsuarioRepository.SaveAsync(updated);
                }
            }
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            _logger.LogError(error, "Could not update the record.");
            ModelState.AddModelError(string.Empty, "No se ha podido guardar el registro: " + error.Message);
            return View(model);
        }

        return RedirectToAction(nameof(Details), new { id });
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(UsuarioController_Delete_GET_attributes) ENABLED START*/
    [Authorize(Roles = "Admin")]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> Delete(int id)
    {
    /*PROTECTED REGION ID(UsuarioController_Delete_GET_body) START*/

        var entity = await _usuarioService.ReadOIDAsync(id);
        if (entity is null) return NotFound();
        return View(UsuarioAssembler.ToViewModel(entity));
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ActionName("Delete")]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(UsuarioController_DeleteConfirmed_POST_attributes) ENABLED START*/
    [Authorize(Roles = "Admin")]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> DeleteConfirmed(int id)
    {
    /*PROTECTED REGION ID(UsuarioController_DeleteConfirmed_POST_body) ENABLED START*/

        // Evitar que el administrador borre su propia sesión activa
        if (int.TryParse(User.Identity?.Name, out var adminId) && adminId == id)
        {
            TempData["Error"] = "No puedes eliminar tu propia cuenta de administrador.";
            return RedirectToAction(nameof(Buscar));
        }

        try
        {
            // 1. Notificaciones del usuario
            if (HttpContext.RequestServices.GetService(typeof(NotificacionService)) is NotificacionService notifService)
            {
                var notifs = (await notifService.ReadAllAsync())
                    .Where(n => n.UsuarioNotificado?.Id == id).ToList();
                foreach (var n in notifs)
                    await notifService.DestroyAsync(n.Id);
            }

            // Obtenemos los viajes del usuario como conductor para limpiar todas sus relaciones hijas
            List<Viaje> viajesUsuario = new();
            HashSet<int> viajesIds = new();
            if (HttpContext.RequestServices.GetService(typeof(ViajeService)) is ViajeService viajeService)
            {
                viajesUsuario = (await viajeService.ReadAllAsync())
                    .Where(v => v.Conductor?.Id == id).ToList();
                viajesIds = viajesUsuario.Select(v => v.Id).ToHashSet();

                // 2. Mensajes enviados por el usuario o pertenecientes a sus viajes
                if (HttpContext.RequestServices.GetService(typeof(MensajeService)) is MensajeService msgService)
                {
                    var msgs = (await msgService.ReadAllAsync())
                        .Where(m => m.Remitente?.Id == id || (m.Viaje != null && viajesIds.Contains(m.Viaje.Id))).ToList();
                    foreach (var m in msgs)
                        await msgService.DestroyAsync(m.Id);
                }

                // 3. Reseñas escritas por el usuario o sobre sus viajes
                if (HttpContext.RequestServices.GetService(typeof(ResenaService)) is ResenaService resenaService)
                {
                    var resenas = (await resenaService.ReadAllAsync())
                        .Where(r => r.Autor?.Id == id || (r.Viaje != null && viajesIds.Contains(r.Viaje.Id))).ToList();
                    foreach (var r in resenas)
                        await resenaService.DestroyAsync(r.Id);
                }

                // 4. Pagos y Reservas del usuario o de sus viajes
                if (HttpContext.RequestServices.GetService(typeof(ReservaService)) is ReservaService reservaService)
                {
                    var reservas = (await reservaService.ReadAllAsync())
                        .Where(r => r.Pasajero?.Id == id || (r.Viaje != null && viajesIds.Contains(r.Viaje.Id))).ToList();
                    var reservasIds = reservas.Select(r => r.Id).ToHashSet();

                    if (HttpContext.RequestServices.GetService(typeof(PagoService)) is PagoService pagoService)
                    {
                        var pagos = (await pagoService.ReadAllAsync())
                            .Where(p => p.Reserva != null && reservasIds.Contains(p.Reserva.Id)).ToList();
                        foreach (var p in pagos)
                            await pagoService.DestroyAsync(p.Id);
                    }

                    foreach (var r in reservas)
                        await reservaService.DestroyAsync(r.Id);
                }

                // 5. Viajes del usuario
                foreach (var v in viajesUsuario)
                    await viajeService.DestroyAsync(v.Id);
            }

            // 6. Vehículos del usuario
            if (HttpContext.RequestServices.GetService(typeof(VehiculoService)) is VehiculoService vehiculoService)
            {
                var vehiculos = (await vehiculoService.ReadAllAsync())
                    .Where(vh => vh.Propietario?.Id == id).ToList();
                foreach (var vh in vehiculos)
                    await vehiculoService.DestroyAsync(vh.Id);
            }

            // 7. Finalmente eliminamos el usuario
            await _usuarioService.DestroyAsync(id);
            TempData["Exito"] = "Usuario eliminado correctamente.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar el usuario {UserId}", id);
            TempData["Error"] = "No se pudo eliminar el usuario: " + ex.Message;
        }

        return RedirectToAction(nameof(Buscar));
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(UsuarioController_ReadFilterByEmail_GET_attributes) ENABLED START*/
    [Authorize(Roles = "Admin")]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> ReadFilterByEmail(string p_email)
    {
    /*PROTECTED REGION ID(UsuarioController_ReadFilterByEmail_GET_body) START*/

        var result = await _usuarioService.ReadFilterByEmailAsync(p_email);
        return Ok(result.Select(UsuarioAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }

    [HttpGet]
    /*PROTECTED REGION ID(UsuarioController_ReadFilterByDni_GET_attributes) ENABLED START*/
    [Authorize(Roles = "Admin")]
    /*PROTECTED REGION END*/
    public async Task<IActionResult> ReadFilterByDni(string p_dni)
    {
    /*PROTECTED REGION ID(UsuarioController_ReadFilterByDni_GET_body) START*/

        var result = await _usuarioService.ReadFilterByDniAsync(p_dni);
        return Ok(result.Select(UsuarioAssembler.ToViewModel).ToList());
    /*PROTECTED REGION END*/
    }
}