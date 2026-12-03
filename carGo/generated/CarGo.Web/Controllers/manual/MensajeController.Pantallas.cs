using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using CarGo.Application.Exceptions;
using CarGo.Web.ViewModels;

namespace CarGo.Web.Controllers;

// Pantallas móviles de mensajería: "Mis mensajes" y chat grupal por viaje.
// Archivo nuevo: HARIA no lo regenera.
public partial class MensajeController
{
    private static readonly CultureInfo CulturaEs = new("es-ES");

    /// <summary>Lista de chats del usuario: un chat por viaje en el que es conductor o pasajero aceptado.</summary>
    [HttpGet]
    public async Task<IActionResult> Conversaciones()
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var viajes = await unitOfWork.ViajeRepository.ReadAllAsync();

        var items = new List<(DateTime Orden, ConversacionItemViewModel Item)>();

        foreach (var viaje in viajes)
        {
            // Solo hay chat si el usuario participa y existe al menos un pasajero aceptado
            if (!PantallasMovilHelper.EsParticipanteChat(viaje, usuarioId)) continue;
            if (!PantallasMovilHelper.TienePasajerosAceptados(viaje)) continue;

            var mensajes = await unitOfWork.MensajeRepository.ReadFilterByViajeAsync(viaje.Id);
            var ultimo = mensajes.OrderByDescending(m => m.FechaHora).FirstOrDefault();

            // Avatar: el del conductor, o el del primer pasajero aceptado si el conductor soy yo
            var soyConductor = viaje.Conductor?.Id == usuarioId;
            var otro = soyConductor
                ? viaje.Reservas.FirstOrDefault(r => r.Estado == CarGo.Domain.Enums.EstadoReserva.Aceptada)?.Pasajero
                : viaje.Conductor;

            string vistaPrevia;
            if (ultimo is null)
            {
                vistaPrevia = "Todavía no hay mensajes";
            }
            else
            {
                var autor = ultimo.Remitente?.Id == usuarioId
                    ? "Tú"
                    : (ultimo.Remitente?.NombreCompleto ?? "").Split(' ').FirstOrDefault() ?? "";
                vistaPrevia = $"{autor}: {ultimo.Contenido}";
            }

            items.Add((ultimo?.FechaHora ?? viaje.FechaHoraSalida, new ConversacionItemViewModel
            {
                ViajeId = viaje.Id,
                Titulo = $"{PantallasMovilHelper.Titulo(viaje)} ({viaje.FechaHoraSalida:dd/MM})",
                VistaPrevia = vistaPrevia,
                UltimoEnvio = ultimo?.FechaHora,
                AvatarUrl = PantallasMovilHelper.AvatarUrl(otro),
                SinLeer = false // TODO: implementar "sin leer" cuando estén listas las demás pantallas
            }));
        }

        return View(items.OrderByDescending(i => i.Orden).Select(i => i.Item).ToList());
    }

    /// <summary>Chat grupal del viaje. Solo el conductor y los pasajeros con reserva aceptada pueden entrar.</summary>
    [HttpGet]
    public async Task<IActionResult> Chat(int viajeId)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var viaje = await unitOfWork.ViajeRepository.ReadAsync(viajeId);
        if (viaje is null) return NotFound();

        if (!PantallasMovilHelper.EsParticipanteChat(viaje, usuarioId))
        {
            TempData["Error"] = "El chat se abre cuando el conductor acepta tu solicitud de reserva.";
            return RedirectToAction(nameof(Conversaciones));
        }

        var mensajes = (await unitOfWork.MensajeRepository.ReadFilterByViajeAsync(viajeId))
            .OrderBy(m => m.FechaHora)
            .Select(m => new ChatMensajeViewModel
            {
                Id = m.Id,
                Contenido = m.Contenido,
                FechaHora = m.FechaHora,
                EsMio = m.Remitente?.Id == usuarioId,
                RemitenteNombre = m.Remitente?.NombreCompleto ?? "Usuario",
                RemitenteEsConductor = m.Remitente?.Id == viaje.Conductor?.Id
            })
            .ToList();

        var salida = viaje.FechaHoraSalida.ToString("dddd d 'de' MMMM, HH:mm", CulturaEs);

        return View(new ChatViewModel
        {
            ViajeId = viajeId,
            Titulo = PantallasMovilHelper.Titulo(viaje),
            Subtitulo = char.ToUpper(salida[0], CulturaEs) + salida[1..],
            AvatarUrl = PantallasMovilHelper.AvatarUrl(viaje.Conductor),
            Mensajes = mensajes
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EnviarAlChat(int viajeId, string? contenido)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        try
        {
            // El servicio ya valida: mensaje no vacío, viaje no cancelado y remitente conductor o pasajero aceptado
            await _mensajeService.EnviarMensajeAsync(viajeId, usuarioId, contenido ?? string.Empty);
        }
        catch (ModelException ex)
        {
            TempData["Error"] = ex.Message;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al enviar un mensaje al chat del viaje {ViajeId}.", viajeId);
            TempData["Error"] = "No se ha podido enviar el mensaje.";
        }

        return RedirectToAction(nameof(Chat), new { viajeId });
    }
}
