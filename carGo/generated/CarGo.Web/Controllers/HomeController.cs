using System.Diagnostics;
using CarGo.Application.Services;
using CarGo.Domain.Enums;
using CarGo.Web.Assemblers;
using CarGo.Web.ViewModels;
using Microsoft.AspNetCore.Mvc;

namespace CarGo.Web.Controllers;

public sealed class HomeController : Controller
{
    private readonly ViajeService _viajeService;

    public HomeController(ViajeService viajeService)
    {
        _viajeService = viajeService;
    }

    [HttpGet]
    public async Task<IActionResult> Index([FromQuery] ViajeBuscarViewModel filtro)
    {
        filtro ??= new ViajeBuscarViewModel();

        if (User.Identity?.IsAuthenticated != true)
        {
            return View(filtro);
        }

        var viajes = (await _viajeService.ReadAllAsync())
            .Where(v => v.Estado == EstadoViaje.Publicado)
            .ToList();

        if (!string.IsNullOrWhiteSpace(filtro.Origen))
        {
            viajes = viajes
                .Where(v => v.Origen != null &&
                            v.Origen.Ciudad.Contains(filtro.Origen.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (!string.IsNullOrWhiteSpace(filtro.Destino))
        {
            viajes = viajes
                .Where(v => v.Destino != null &&
                            v.Destino.Ciudad.Contains(filtro.Destino.Trim(), StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        if (filtro.FechaDesde.HasValue)
        {
            viajes = viajes
                .Where(v => v.FechaHoraSalida >= filtro.FechaDesde.Value)
                .ToList();
        }

        if (filtro.PlazasMinimas.HasValue)
        {
            viajes = viajes
                .Where(v => v.NumPlazasDisponibles >= filtro.PlazasMinimas.Value)
                .ToList();
        }

        if (filtro.PermiteMascotas)
        {
            viajes = viajes.Where(v => v.PermiteMascotas).ToList();
        }

        if (filtro.PermiteEquipaje)
        {
            viajes = viajes.Where(v => v.PermiteEquipaje).ToList();
        }

        filtro.Resultados = viajes
            .Select(ViajeAssembler.ToViewModel)
            .ToList();

        return View(filtro);
    }

    public IActionResult Privacy() => View();

    public IActionResult SobreNosotros() => View();

    public IActionResult Ayuda() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
}