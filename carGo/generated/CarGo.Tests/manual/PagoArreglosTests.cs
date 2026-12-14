using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Application.UseCases.Pago;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;
using CarGo.Domain.ValueObjects;
using CarGo.Infrastructure.Services;
using Moq;

namespace CarGo.Tests.Manual;

/// <summary>Pruebas de los arreglos de Pago (reembolso entre peticiones, mensajes de error, reservas no aceptadas).</summary>
public sealed class PagoArreglosTests
{
    [Fact]
    public async Task Pasarela_ReembolsoConOtraInstancia_Funciona()
    {
        // Antes cada petición web creaba una pasarela vacía y el reembolso fallaba siempre.
        var pasarelaDelPago = new PasarelaPagoSimulada();
        var pasarelaDelReembolso = new PasarelaPagoSimulada();

        var id = await pasarelaDelPago.RealizarPagoAsync(1, 10);

        await pasarelaDelReembolso.ReembolsarPagoAsync(id);
    }

    [Fact]
    public async Task Pasarela_ReembolsarDosVeces_Falla()
    {
        var pasarela = new PasarelaPagoSimulada();
        var id = await pasarela.RealizarPagoAsync(1, 10);

        await pasarela.ReembolsarPagoAsync(id);

        await Assert.ThrowsAsync<InvalidOperationException>(() => new PasarelaPagoSimulada().ReembolsarPagoAsync(id));
    }

    [Fact]
    public async Task Pasarela_TransaccionAjena_Falla()
    {
        await Assert.ThrowsAsync<InvalidOperationException>(() => new PasarelaPagoSimulada().ReembolsarPagoAsync("OTRA-123"));
    }

    [Fact]
    public async Task RealizarYReembolsar_EnDosCasosDeUsoDistintos_Funciona()
    {
        var pago = new Pago
        {
            Id = 40,
            Estado = EstadoPago.Pendiente,
            Monto = new Dinero { Moneda = EnumMoneda.EUR, Cantidad = 12 },
            Reserva = new Reserva { Id = 1, Estado = EstadoReserva.Aceptada }
        };

        // Petición 1: pagar
        await CrearUseCase(pago, new PasarelaPagoSimulada()).RealizarPagoAsync(40);
        Assert.Equal(EstadoPago.Completado, pago.Estado);

        // Petición 2: reembolsar con todo nuevo (otra pasarela, otro caso de uso)
        await CrearUseCase(pago, new PasarelaPagoSimulada()).ReembolsarPagoAsync(40);
        Assert.Equal(EstadoPago.Reembolsado, pago.Estado);
    }

    [Fact]
    public async Task RealizarPago_ReservaCancelada_LanzaErrorClaro()
    {
        var pago = new Pago
        {
            Id = 41,
            Estado = EstadoPago.Pendiente,
            Monto = new Dinero { Moneda = EnumMoneda.EUR, Cantidad = 12 },
            Reserva = new Reserva { Id = 1, Estado = EstadoReserva.Cancelada }
        };

        var error = await Assert.ThrowsAsync<ModelException>(
            () => CrearUseCase(pago, new PasarelaPagoSimulada()).RealizarPagoAsync(41));

        Assert.Equal("Solo se pueden pagar reservas aceptadas por el conductor.", error.Message);
        Assert.Equal(EstadoPago.Pendiente, pago.Estado);
    }

    [Fact]
    public async Task RealizarPago_PagoYaCompletado_MuestraElMotivoReal()
    {
        // Antes el usuario veía "Application error while executing use case..."
        var pago = new Pago
        {
            Id = 42,
            Estado = EstadoPago.Completado,
            Monto = new Dinero { Moneda = EnumMoneda.EUR, Cantidad = 12 },
            Reserva = null!
        };

        var error = await Assert.ThrowsAsync<ModelException>(
            () => CrearUseCase(pago, new PasarelaPagoSimulada()).RealizarPagoAsync(42));

        Assert.Equal("Solo se pueden realizar pagos pendientes.", error.Message);
    }

    [Fact]
    public async Task RealizarPago_ImporteCero_LanzaErrorClaro()
    {
        var pago = new Pago
        {
            Id = 43,
            Estado = EstadoPago.Pendiente,
            Monto = new Dinero { Moneda = EnumMoneda.EUR, Cantidad = 0 },
            Reserva = null!
        };

        var error = await Assert.ThrowsAsync<ModelException>(
            () => CrearUseCase(pago, new PasarelaPagoSimulada()).RealizarPagoAsync(43));

        Assert.Equal("El pago no tiene un importe válido.", error.Message);
    }

    // Repositorio de notificaciones simulado, para comprobar a quién se avisa
    // xUnit crea una instancia nueva de la clase por cada prueba, así que cada prueba tiene el suyo
    private readonly Mock<INotificacionRepository> Notificaciones = new();

    private static Pago PagoCompletadoDeViaje(int id, out Usuario pasajero, out Usuario conductor)
    {
        pasajero = new Usuario { Id = 20, NombreCompleto = "Ada" };
        conductor = new Usuario { Id = 10 };
        var viaje = new Viaje { Id = 1, Conductor = conductor };
        var reserva = new Reserva { Id = 8, Estado = EstadoReserva.Aceptada, Pasajero = pasajero, Viaje = viaje };
        var pago = new Pago
        {
            Id = id,
            Estado = EstadoPago.Completado,
            Monto = new Dinero { Moneda = EnumMoneda.EUR, Cantidad = 12 },
            IdTransaccionPasarela = $"SIM-test{id}",
            Reserva = reserva
        };
        reserva.Pago = pago;
        return pago;
    }

    [Fact]
    public async Task SolicitarReembolso_ElPasajero_QuedaPendienteDelConductor()
    {
        var pago = PagoCompletadoDeViaje(50, out _, out var conductor);

        await CrearUseCase(pago, new PasarelaPagoSimulada()).SolicitarReembolsoAsync(50, 20);

        // No se devuelve el dinero todavía: decide el conductor, que recibe un aviso
        Assert.Equal(EstadoPago.ReembolsoSolicitado, pago.Estado);
        Notificaciones.Verify(
            n => n.SaveAsync(It.Is<Notificacion>(x => x.UsuarioNotificado == conductor)),
            Times.Once);
    }

    [Fact]
    public async Task SolicitarReembolso_OtroUsuario_LanzaError()
    {
        var pago = PagoCompletadoDeViaje(51, out _, out _);

        await Assert.ThrowsAsync<ModelException>(
            () => CrearUseCase(pago, new PasarelaPagoSimulada()).SolicitarReembolsoAsync(51, 10)); // el conductor no puede pedirlo

        Assert.Equal(EstadoPago.Completado, pago.Estado);
    }

    [Fact]
    public async Task RechazarReembolso_ElConductor_ElPagoVuelveACompletadoYSeAvisaAlPasajero()
    {
        var pago = PagoCompletadoDeViaje(52, out var pasajero, out _);
        pago.Estado = EstadoPago.ReembolsoSolicitado;

        await CrearUseCase(pago, new PasarelaPagoSimulada()).RechazarReembolsoAsync(52, 10);

        Assert.Equal(EstadoPago.Completado, pago.Estado);
        Notificaciones.Verify(
            n => n.SaveAsync(It.Is<Notificacion>(x => x.UsuarioNotificado == pasajero)),
            Times.Once);
    }

    [Fact]
    public async Task RechazarReembolso_ElPasajero_LanzaError()
    {
        var pago = PagoCompletadoDeViaje(53, out _, out _);
        pago.Estado = EstadoPago.ReembolsoSolicitado;

        await Assert.ThrowsAsync<ModelException>(
            () => CrearUseCase(pago, new PasarelaPagoSimulada()).RechazarReembolsoAsync(53, 20));

        Assert.Equal(EstadoPago.ReembolsoSolicitado, pago.Estado);
    }

    [Fact]
    public async Task AprobarReembolso_DesdeSolicitud_DevuelveElDinero()
    {
        var pago = PagoCompletadoDeViaje(54, out var pasajero, out _);
        pago.Estado = EstadoPago.ReembolsoSolicitado;

        // Aprobar = el reembolso de siempre, que ahora también acepta pagos con solicitud
        await CrearUseCase(pago, new PasarelaPagoSimulada()).ReembolsarPagoAsync(54);

        Assert.Equal(EstadoPago.Reembolsado, pago.Estado);
        Notificaciones.Verify(
            n => n.SaveAsync(It.Is<Notificacion>(x => x.UsuarioNotificado == pasajero)),
            Times.Once);
    }

    [Fact]
    public async Task AprobarReembolso_ReservaAceptada_LaCancelaYLiberaLaPlaza()
    {
        var pago = PagoCompletadoDeViaje(55, out var pasajero, out _);
        pago.Estado = EstadoPago.ReembolsoSolicitado;
        var reserva = pago.Reserva;
        var viaje = reserva.Viaje;
        reserva.NumPlazasReservadas = 2;
        viaje.NumPlazasDisponibles = 1;
        viaje.Pasajero.Add(pasajero);
        pasajero.Viajespasajero.Add(viaje);

        await CrearUseCase(pago, new PasarelaPagoSimulada()).ReembolsarPagoAsync(55);

        Assert.Equal(EstadoPago.Reembolsado, pago.Estado);
        Assert.Equal(EstadoReserva.Cancelada, reserva.Estado);
        Assert.Equal(3, viaje.NumPlazasDisponibles);
        Assert.DoesNotContain(pasajero, viaje.Pasajero);
        Assert.DoesNotContain(viaje, pasajero.Viajespasajero);
    }

    [Fact]
    public async Task Reembolsar_ReservaYaCancelada_NoDevuelvePlazasOtraVez()
    {
        var pago = PagoCompletadoDeViaje(56, out _, out _);
        pago.Estado = EstadoPago.ReembolsoSolicitado;
        pago.Reserva.Estado = EstadoReserva.Cancelada;   // la canceló el pasajero (ya devolvió las plazas)
        pago.Reserva.NumPlazasReservadas = 2;
        pago.Reserva.Viaje.NumPlazasDisponibles = 3;

        await CrearUseCase(pago, new PasarelaPagoSimulada()).ReembolsarPagoAsync(56);

        Assert.Equal(EstadoPago.Reembolsado, pago.Estado);
        Assert.Equal(3, pago.Reserva.Viaje.NumPlazasDisponibles);
    }

    private PagoUseCase CrearUseCase(Pago pago, IPasarelaPago pasarela)
    {
        var repo = new Mock<IPagoRepository>();
        repo.Setup(r => r.ReadAsync(pago.Id)).ReturnsAsync(pago);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.PagoRepository).Returns(repo.Object);
        unitOfWork.Setup(u => u.NotificacionRepository).Returns(Notificaciones.Object);
        // Al aprobar un reembolso también se cancela la reserva (reserva, viaje y pasajero)
        unitOfWork.Setup(u => u.ReservaRepository).Returns(new Mock<IReservaRepository>().Object);
        unitOfWork.Setup(u => u.ViajeRepository).Returns(new Mock<IViajeRepository>().Object);
        unitOfWork.Setup(u => u.UsuarioRepository).Returns(new Mock<IUsuarioRepository>().Object);

        var utils = new Mock<IUnitOfWorkUtils>();
        utils.Setup(u => u.GetService<IPasarelaPago>()).Returns(pasarela);

        return new PagoUseCase(unitOfWork.Object, utils.Object);
    }
}
