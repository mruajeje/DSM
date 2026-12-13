using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using CarGo.Application.Exceptions;
using CarGo.Web.ViewModels;

namespace CarGo.Web.Controllers;

// Pantalla de mensajería "Mis mensajes": lista de chats, chat grupal por viaje y tarjeta de la reserva.
// Archivo nuevo: HARIA no lo regenera.
public partial class MensajeController
{
    private static readonly CultureInfo CulturaEs = new("es-ES");

    // "Sin leer": se guarda en una cookie la última vez que el usuario abrió cada chat.
    // (La entidad Mensaje no tiene campo "leído"; para hacerlo en base de datos habría que añadirlo en el TDM.)
    private static string CookieVisto(int usuarioId, int viajeId) => $"cargo_chat_visto_{usuarioId}_{viajeId}";

    private DateTime? UltimaVisita(int usuarioId, int viajeId)
    {
        var valor = Request.Cookies[CookieVisto(usuarioId, viajeId)];
        return long.TryParse(valor, NumberStyles.Integer, CultureInfo.InvariantCulture, out var ticks)
            && ticks > 0 && ticks <= DateTime.MaxValue.Ticks
            ? new DateTime(ticks)
            : null;
    }

    private void MarcarVisto(int usuarioId, int viajeId)
    {
        Response.Cookies.Append(
            CookieVisto(usuarioId, viajeId),
            DateTime.Now.Ticks.ToString(CultureInfo.InvariantCulture),
            new Microsoft.AspNetCore.Http.CookieOptions
            {
                HttpOnly = true,
                Secure = true,
                SameSite = Microsoft.AspNetCore.Http.SameSiteMode.Lax,
                IsEssential = true,
                Expires = DateTimeOffset.Now.AddDays(60)
            });
    }

    /// <summary>
    /// Pantalla "Mis mensajes" (mockup web): lista de chats a la izquierda, chat abierto en el
    /// centro y tarjeta de la reserva a la derecha. Hay un chat por viaje en el que el usuario
    /// es conductor o pasajero aceptado.
    /// </summary>
    /// <param name="viajeId">Chat que se abre. Si no se indica, se abre el más reciente.</param>
    /// <param name="filtro">"todos", "noleidos" o "leidos".</param>
    [HttpGet]
    public async Task<IActionResult> Conversaciones(int? viajeId, string? filtro)
    {
        if (!int.TryParse(User.Identity?.Name, out var usuarioId)) return Challenge();

        filtro = filtro is "noleidos" or "leidos" ? filtro : "todos";

        await using var unitOfWork = _formUnitOfWorkFactory.Create();
        var viajes = await unitOfWork.ViajeRepository.ReadAllAsync();

        var items = new List<(DateTime Orden, ConversacionItemViewModel Item, CarGo.Domain.Entities.Viaje Viaje)>();

        foreach (var viaje in viajes)
        {
            // Solo hay chat si el usuario participa y existe al menos un pasajero aceptado
            if (!PantallasMovilHelper.EsParticipanteChat(viaje, usuarioId)) continue;
            if (!PantallasMovilHelper.TienePasajerosAceptados(viaje)) continue;

            var mensajes = await unitOfWork.MensajeRepository.ReadFilterByViajeAsync(viaje.Id);
            var ultimo = mensajes.OrderByDescending(m => m.FechaHora).FirstOrDefault();
            var otros = OtrosParticipantes(viaje, usuarioId);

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
                Titulo = TituloViaje(viaje),
                VistaPrevia = vistaPrevia,
                UltimoEnvio = ultimo?.FechaHora,
                AvatarUrl = PantallasMovilHelper.AvatarUrl(otros.FirstOrDefault()),
                Avatares = otros.Take(3).Select(PantallasMovilHelper.AvatarUrl).ToList(),
                // Sin leer: el último mensaje es de otra persona y llegó después de mi última visita al chat
                SinLeer = ultimo is not null
                    && ultimo.Remitente?.Id != usuarioId
                    && (UltimaVisita(usuarioId, viaje.Id) is not DateTime visto || ultimo.FechaHora > visto)
            }, viaje));
        }

        // Los chats más recientes primero
        items = items.OrderByDescending(i => i.Orden).ToList();

        var modelo = new MisMensajesViewModel
        {
            Filtro = filtro,
            TieneChats = items.Count > 0,
            ChatElegido = viajeId.HasValue
        };

        // Chat abierto: el que se ha pedido o, si no, el más reciente
        var elegido = viajeId.HasValue
            ? items.FirstOrDefault(i => i.Item.ViajeId == viajeId.Value)
            : items.FirstOrDefault();

        if (viajeId.HasValue && elegido.Item is null)
        {
            // Se ha pedido un chat en el que el usuario no participa (o que no existe)
            TempData["Error"] = "El chat se abre cuando el conductor acepta tu solicitud de reserva.";
            return RedirectToAction(nameof(Conversaciones), new { filtro });
        }

        if (elegido.Item is not null)
        {
            var viaje = elegido.Viaje;
            modelo.Chat = await CrearChatAsync(unitOfWork, viaje, usuarioId);
            modelo.Reserva = CrearResumenReserva(viaje, usuarioId);

            // Al abrir el chat, todos sus mensajes pasan a estar leídos
            MarcarVisto(usuarioId, viaje.Id);
            elegido.Item.SinLeer = false;
        }

        modelo.Conversaciones = items
            .Select(i => i.Item)
            .Where(c => filtro == "todos" || (filtro == "noleidos" ? c.SinLeer : !c.SinLeer))
            .ToList();

        return View(modelo);
    }

    /// <summary>
    /// Antes el chat era otra pantalla. Ahora está dentro de "Mis mensajes", así que esta acción
    /// solo redirige (los enlaces "Abrir chat del viaje" de Pagar y del detalle del viaje siguen valiendo).
    /// </summary>
    [HttpGet]
    public IActionResult Chat(int viajeId) =>
        RedirectToAction(nameof(Conversaciones), new { viajeId });

    // ───────────── Métodos auxiliares de la pantalla ─────────────

    /// <summary>Título de la tarjeta, como en el mockup: "Viaje Alicante - Callosa".</summary>
    private static string TituloViaje(CarGo.Domain.Entities.Viaje viaje) =>
        $"Viaje {viaje.Origen?.Ciudad} - {viaje.Destino?.Ciudad}";

    /// <summary>Las otras personas del chat: primero el conductor y después los pasajeros aceptados.</summary>
    private static List<CarGo.Domain.Entities.Usuario> OtrosParticipantes(CarGo.Domain.Entities.Viaje viaje, int usuarioId)
    {
        var otros = new List<CarGo.Domain.Entities.Usuario>();
        if (viaje.Conductor is not null && viaje.Conductor.Id != usuarioId)
        {
            otros.Add(viaje.Conductor);
        }

        foreach (var reserva in viaje.Reservas.Where(r => r.Estado == CarGo.Domain.Enums.EstadoReserva.Aceptada))
        {
            if (reserva.Pasajero is not null && reserva.Pasajero.Id != usuarioId && otros.All(u => u.Id != reserva.Pasajero.Id))
            {
                otros.Add(reserva.Pasajero);
            }
        }
        return otros;
    }

    /// <summary>Texto bajo el título del chat: "Pasajero y tú", "Conductor, 2 pasajeros y tú"...</summary>
    private static string TextoParticipantes(CarGo.Domain.Entities.Viaje viaje, int usuarioId)
    {
        var partes = new List<string>();
        if (viaje.Conductor is not null && viaje.Conductor.Id != usuarioId)
        {
            partes.Add("Conductor");
        }

        int pasajeros = OtrosParticipantes(viaje, usuarioId).Count(u => u.Id != viaje.Conductor?.Id);
        if (pasajeros == 1) partes.Add("Pasajero");
        else if (pasajeros > 1) partes.Add($"{pasajeros} pasajeros");

        return partes.Count == 0 ? "Solo tú" : string.Join(", ", partes) + " y tú";
    }

    /// <summary>Mensajes del chat abierto, del más antiguo al más nuevo.</summary>
    private static async Task<ChatViewModel> CrearChatAsync(CarGo.Application.Abstractions.IUnitOfWork unitOfWork, CarGo.Domain.Entities.Viaje viaje, int usuarioId)
    {
        var mensajes = (await unitOfWork.MensajeRepository.ReadFilterByViajeAsync(viaje.Id))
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
        var otros = OtrosParticipantes(viaje, usuarioId);

        return new ChatViewModel
        {
            ViajeId = viaje.Id,
            Titulo = TituloViaje(viaje),
            Subtitulo = char.ToUpper(salida[0], CulturaEs) + salida[1..],
            AvatarUrl = PantallasMovilHelper.AvatarUrl(viaje.Conductor),
            Mensajes = mensajes,
            // En un viaje cancelado el chat queda en solo lectura (el servicio tampoco deja enviar)
            PuedeEscribir = viaje.Estado != CarGo.Domain.Enums.EstadoViaje.Cancelado,
            Participantes = TextoParticipantes(viaje, usuarioId),
            Avatares = otros.Take(3).Select(PantallasMovilHelper.AvatarUrl).ToList()
        };
    }

    /// <summary>
    /// Datos de la tarjeta de la derecha. El pasajero ve su reserva; el conductor ve el viaje
    /// con el total de plazas reservadas por los pasajeros aceptados.
    /// </summary>
    private static ReservaChatViewModel CrearResumenReserva(CarGo.Domain.Entities.Viaje viaje, int usuarioId)
    {
        bool esConductor = viaje.Conductor?.Id == usuarioId;
        var aceptadas = viaje.Reservas.Where(r => r.Estado == CarGo.Domain.Enums.EstadoReserva.Aceptada).ToList();
        var miReserva = aceptadas.FirstOrDefault(r => r.Pasajero?.Id == usuarioId);

        return new ReservaChatViewModel
        {
            EsConductor = esConductor,
            ViajeId = viaje.Id,
            ReservaId = miReserva?.Id,
            Titulo = TituloViaje(viaje),
            PlazasReservadas = esConductor ? aceptadas.Sum(r => r.NumPlazasReservadas) : miReserva?.NumPlazasReservadas ?? 0,
            FechaHoraSalida = viaje.FechaHoraSalida,
            PermiteMascotas = viaje.PermiteMascotas,
            PermiteEquipaje = viaje.PermiteEquipaje,
            OrigenCiudad = viaje.Origen?.Ciudad ?? string.Empty,
            DestinoCiudad = viaje.Destino?.Ciudad ?? string.Empty,
            OrigenLat = viaje.Origen?.Latitud ?? 0,
            OrigenLng = viaje.Origen?.Longitud ?? 0,
            DestinoLat = viaje.Destino?.Latitud ?? 0,
            DestinoLng = viaje.Destino?.Longitud ?? 0
        };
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

        // Vuelve a "Mis mensajes" con el mismo chat abierto
        return RedirectToAction(nameof(Conversaciones), new { viajeId });
    }
}
