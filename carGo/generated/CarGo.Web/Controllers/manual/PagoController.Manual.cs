// HARIA-WEB MVC managed manual-controller
/*PROTECTED REGION ID(PagoController_manual_usings) ENABLED START*/
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using CarGo.Domain.Entities;
using CarGo.Application.Abstractions;
using CarGo.Application.Services;
using CarGo.Web.Assemblers;

using CarGo.Domain.Enums;
using CarGo.Domain.ValueObjects;
using CarGo.Application.Exceptions;
/*PROTECTED REGION END*/

namespace CarGo.Web.Controllers;

// Class-level authorization applies to both partial files.
// [Authorize(Roles = "Admin")]
/*PROTECTED REGION ID(PagoController_manual_class_attributes) ENABLED START*/
// Class-level authorization applies to both partial files.
// [Authorize(Roles = "Admin")]
/*PROTECTED REGION END*/
public partial class PagoController
{
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> PagarMiReserva(int reservaId)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioSesionId) || usuarioSesionId <= 0)
        {
            return Challenge();
        }

        try
        {
            await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();
            var reserva = await unitOfWork.ReservaRepository.ReadAsync(reservaId);
            if (reserva is null)
            {
                TempData["Error"] = "La reserva indicada no existe.";
                return RedirectToAction("Gestionar", "Reserva");
            }

            if (reserva.Pasajero?.Id != usuarioSesionId && !User.IsInRole("Admin"))
            {
                return Forbid();
            }

            if (reserva.Estado != EstadoReserva.Aceptada)
            {
                TempData["Error"] = "Solo se pueden pagar reservas aceptadas.";
                return RedirectToAction("Gestionar", "Reserva");
            }

            bool yaExistia = reserva.Pago is not null;
            await AsegurarPagoPendienteAsync(unitOfWork, reserva, "MVC.Pago.CrearDesdeReserva");

            TempData["Exito"] = yaExistia
                ? "Tu pago ya está generado. Puedes completarlo desde aquí."
                : "Pago generado en estado Pendiente. Pulsa «Realizar pago» para completarlo.";
        }
        catch (ModelException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al generar el pago de la reserva {ReservaId}.", reservaId);
            TempData["Error"] = "No se ha podido generar el pago.";
        }

        return RedirectToAction(nameof(Gestionar));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(PagoController_RealizarPago_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> RealizarPago(int p_oid)
    {
    /*PROTECTED REGION ID(PagoController_RealizarPago_POST_body) ENABLED START*/

        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        try
        {
            await using var unitOfWork = _useCaseUnitOfWorkFactory.Create(); //abre una sesion de trabajo para el caso de uso

            var pago = await unitOfWork.PagoRepository.ReadAsync(p_oid);
            if (pago is null)
            {
                TempData["Error"] = "El pago indicado no existe.";
                return RedirectToAction(nameof(Gestionar));
            }

            // Solo paga el pasajero de la reserva (o un administrador)
            if (!PuedePagar(pago, usuarioId)) return Forbid();

            var useCase = new CarGo.Application.UseCases.Pago.PagoUseCase(unitOfWork, ObtenerUtilidades());
            await useCase.RealizarPagoAsync(p_oid);
            TempData["Exito"] = "Pago realizado correctamente.";
        }
        catch (ModelException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al realizar el pago {PagoId}.", p_oid);
            TempData["Error"] = "No se ha podido realizar el pago.";
        }

        return VolverAPantallaDeOrigen();
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(PagoController_ReembolsarPago_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> ReembolsarPago(int p_oid)
    {
    /*PROTECTED REGION ID(PagoController_ReembolsarPago_POST_body) ENABLED START*/

        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        try
        {
            await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();

            var pago = await unitOfWork.PagoRepository.ReadAsync(p_oid);
            if (pago is null)
            {
                TempData["Error"] = "El pago indicado no existe.";
                return RedirectToAction(nameof(Gestionar));
            }

            // Solo reembolsa el conductor del viaje (o un administrador)
            if (!PuedeReembolsar(pago, usuarioId)) return Forbid();

            var useCase = new CarGo.Application.UseCases.Pago.PagoUseCase(unitOfWork, ObtenerUtilidades());
            await useCase.ReembolsarPagoAsync(p_oid);
            TempData["Exito"] = "Pago reembolsado. Se ha avisado al pasajero.";
        }
        catch (ModelException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al reembolsar el pago {PagoId}.", p_oid);
            TempData["Error"] = "No se ha podido reembolsar el pago.";
        }

        return VolverAPantallaDeOrigen();
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(PagoController_SolicitarReembolso_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> SolicitarReembolso(int p_oid, int p_usuario_oid)
    {
    /*PROTECTED REGION ID(PagoController_SolicitarReembolso_POST_body) ENABLED START*/

        // El usuario se toma siempre de la sesión, nunca del formulario
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        try
        {
            await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();
            var useCase = new CarGo.Application.UseCases.Pago.PagoUseCase(unitOfWork, ObtenerUtilidades());
            await useCase.SolicitarReembolsoAsync(p_oid, usuarioId);
            TempData["Exito"] = "Solicitud de reembolso enviada. El conductor decidirá si te devuelve el dinero.";
        }
        catch (ModelException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al solicitar el reembolso del pago {PagoId}.", p_oid);
            TempData["Error"] = "No se ha podido solicitar el reembolso.";
        }

        return VolverAPantallaDeOrigen();
    /*PROTECTED REGION END*/
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    /*PROTECTED REGION ID(PagoController_RechazarReembolso_POST_attributes) START*/
    /*PROTECTED REGION END*/
    public async Task<IActionResult> RechazarReembolso(int p_oid, int p_conductor_oid)
    {
    /*PROTECTED REGION ID(PagoController_RechazarReembolso_POST_body) ENABLED START*/

        // El conductor se toma siempre de la sesión, nunca del formulario
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        try
        {
            await using var unitOfWork = _useCaseUnitOfWorkFactory.Create();
            var useCase = new CarGo.Application.UseCases.Pago.PagoUseCase(unitOfWork, ObtenerUtilidades());
            await useCase.RechazarReembolsoAsync(p_oid, usuarioId);
            TempData["Exito"] = "Reembolso rechazado. Se ha avisado al pasajero.";
        }
        catch (ModelException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al rechazar el reembolso del pago {PagoId}.", p_oid);
            TempData["Error"] = "No se ha podido rechazar el reembolso.";
        }

        return VolverAPantallaDeOrigen();
    /*PROTECTED REGION END*/
    }

    // ───────────── Métodos auxiliares (compartidos con PagoController.Pantallas y .Gestion) ─────────────

    /// <summary>
    /// Los botones de pago también están en "Mis reservas" y en la pantalla Pagar. Esos formularios
    /// envían un campo oculto "volver" para que, tras la acción, el usuario regrese a donde estaba.
    /// </summary>
    private IActionResult VolverAPantallaDeOrigen()
    {
        var volver = Request.HasFormContentType ? Request.Form["volver"].ToString() : string.Empty;

        // Dirección de una pantalla de esta web (detalle de la reserva, resultados de búsqueda...)
        if (volver.StartsWith('/') && Url.IsLocalUrl(volver))
        {
            return LocalRedirect(volver);
        }

        if (volver == "reservas")
        {
            return RedirectToAction("Gestionar", "Reserva");
        }

        if (volver == "pagar" && int.TryParse(Request.Form["reservaId"].ToString(), out var reservaId))
        {
            return RedirectToAction(nameof(Pagar), new { reservaId });
        }

        return RedirectToAction(nameof(Gestionar));
    }

    /// <summary>
    /// Devuelve las utilidades (con la pasarela) registradas en Program.cs.
    /// Si Program.cs se regenerase y se perdiera el registro, crea uno de respaldo
    /// (la pasarela simulada comparte sus datos entre instancias, así que sigue funcionando).
    /// </summary>
    private IUnitOfWorkUtils ObtenerUtilidades()
    {
        var utils = HttpContext.RequestServices.GetService<IUnitOfWorkUtils>();
        if (utils is not null && utils.GetService<IPasarelaPago>() is not null)
        {
            return utils;
        }

        var servicios = new ServiceCollection();
        CarGo.Infrastructure.Utils.Manual.ExternalUtilRegistration.Register(
            servicios,
            HttpContext.RequestServices.GetRequiredService<Microsoft.Extensions.Configuration.IConfiguration>());
        var proveedor = servicios.BuildServiceProvider();
        HttpContext.Response.RegisterForDispose(proveedor);
        return new CarGo.Infrastructure.Utils.Generated.UnitOfWorkUtils(proveedor);
    }

    /// <summary>Puede pagar el pasajero de la reserva o un administrador.</summary>
    private bool PuedePagar(Pago pago, int usuarioId) =>
        User.IsInRole("Admin") || pago.Reserva?.Pasajero?.Id == usuarioId;

    /// <summary>Puede reembolsar el conductor del viaje o un administrador.</summary>
    private bool PuedeReembolsar(Pago pago, int usuarioId) =>
        User.IsInRole("Admin") || pago.Reserva?.Viaje?.Conductor?.Id == usuarioId;

    /// <summary>Puede ver el pago quien puede pagarlo o reembolsarlo.</summary>
    private bool PuedeVer(Pago pago, int usuarioId) =>
        PuedePagar(pago, usuarioId) || PuedeReembolsar(pago, usuarioId);

    /// <summary>
    /// Si la reserva no tiene pago, crea uno Pendiente con el importe calculado en el servidor.
    /// Devuelve el pago (nuevo o el que ya existía).
    /// </summary>
    private static async Task<Pago> AsegurarPagoPendienteAsync(IUnitOfWork unitOfWork, Reserva reserva, string operacion)
    {
        if (reserva.Pago is not null)
        {
            return reserva.Pago;
        }

        var viaje = reserva.Viaje ?? throw new ModelException("La reserva no tiene un viaje asociado.");
        var importe = (viaje.Precio?.Cantidad ?? 0) * reserva.NumPlazasReservadas;
        var moneda = viaje.Precio?.Moneda ?? EnumMoneda.EUR;

        if (importe <= 0)
        {
            throw new ModelException("Este viaje es gratuito: no hay nada que pagar.");
        }

        await unitOfWork.BeginTransactionAsync(operacion);
        try
        {
            var pago = new Pago
            {
                Monto = new Dinero { Moneda = moneda, Cantidad = importe },
                FechaPago = DateTime.Now,
                Estado = EstadoPago.Pendiente,
                Reserva = reserva
            };
            reserva.Pago = pago;
            await unitOfWork.PagoRepository.SaveAsync(pago);
            await unitOfWork.ReservaRepository.SaveAsync(reserva);
            await unitOfWork.CommitAsync();
            return pago;
        }
        catch
        {
            await unitOfWork.RollbackAsync();
            throw;
        }
    }
}
