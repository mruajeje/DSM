using System.Threading.Tasks;
using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Application.Services;
using CarGo.Application.UseCases.Reserva;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;
using CarGo.Domain.ValueObjects;
using CarGo.Infrastructure.Services;
using Moq;
using Xunit;

namespace CarGo.Tests.Manual;

public class ViajeServiceReservaTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock;
    private readonly Mock<IReservaRepository> _reservaRepoMock;
    private readonly Mock<IViajeRepository> _viajeRepoMock;
    private readonly Mock<IUsuarioRepository> _usuarioRepoMock;
    private readonly Mock<IPagoRepository> _pagoRepoMock;
    private readonly Mock<INotificacionRepository> _notificacionRepoMock;
    private readonly Mock<IUnitOfWorkUtils> _utilsMock;
    private readonly ReservaService _service;
    private readonly ReservaUseCase _useCase;

    public ViajeServiceReservaTests()
    {
        _unitOfWorkMock = new Mock<IUnitOfWork>();
        _reservaRepoMock = new Mock<IReservaRepository>();
        _viajeRepoMock = new Mock<IViajeRepository>();
        _usuarioRepoMock = new Mock<IUsuarioRepository>();
        _pagoRepoMock = new Mock<IPagoRepository>();
        _notificacionRepoMock = new Mock<INotificacionRepository>();

        _unitOfWorkMock.Setup(u => u.ReservaRepository).Returns(_reservaRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.ViajeRepository).Returns(_viajeRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.UsuarioRepository).Returns(_usuarioRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.PagoRepository).Returns(_pagoRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.NotificacionRepository).Returns(_notificacionRepoMock.Object);

        // Utilidades con la pasarela simulada, como en la aplicación web
        _utilsMock = new Mock<IUnitOfWorkUtils>();
        _utilsMock.Setup(u => u.GetService<IPasarelaPago>()).Returns(new PasarelaPagoSimulada());

        _service = new ReservaService(_unitOfWorkMock.Object);
        _useCase = new ReservaUseCase(_unitOfWorkMock.Object, _utilsMock.Object);
    }

    [Fact]
    public async Task RechazarPasajero_ConductorValidoYReservaPendiente_CambiaEstadoARechazada()
    {
        // Arrange
        int conductorId = 10;
        var viaje = new Viaje { Id = 1, Conductor = new Usuario { Id = conductorId } };
        var reserva = new Reserva { Id = 5, Estado = EstadoReserva.Pendiente, Viaje = viaje };

        _reservaRepoMock.Setup(r => r.ReadAsync(5)).ReturnsAsync(reserva);

        // Act
        await _service.RechazarPasajeroAsync(5, conductorId);

        // Assert
        Assert.Equal(EstadoReserva.Rechazada, reserva.Estado);
        _reservaRepoMock.Verify(r => r.SaveAsync(reserva), Times.Once);
    }

    [Fact]
    public async Task RechazarPasajero_AvisaAlPasajero()
    {
        var pasajero = new Usuario { Id = 20 };
        var viaje = new Viaje { Id = 1, Conductor = new Usuario { Id = 10 } };
        var reserva = new Reserva { Id = 5, Estado = EstadoReserva.Pendiente, Viaje = viaje, Pasajero = pasajero };

        _reservaRepoMock.Setup(r => r.ReadAsync(5)).ReturnsAsync(reserva);

        await _service.RechazarPasajeroAsync(5, 10);

        _notificacionRepoMock.Verify(
            n => n.SaveAsync(It.Is<Notificacion>(x => x.UsuarioNotificado == pasajero)),
            Times.Once);
    }

    [Fact]
    public async Task RechazarPasajero_UsuarioNoEsConductor_LanzaModelException()
    {
        // Arrange
        var viaje = new Viaje { Id = 1, Conductor = new Usuario { Id = 10 } };
        var reserva = new Reserva { Id = 5, Estado = EstadoReserva.Pendiente, Viaje = viaje };

        _reservaRepoMock.Setup(r => r.ReadAsync(5)).ReturnsAsync(reserva);

        // Act & Assert
        await Assert.ThrowsAsync<ModelException>(() => _service.RechazarPasajeroAsync(5, 99));
    }

    [Fact]
    public async Task CancelarReserva_ReservaAceptada_DevuelvePlazasYMarcaCancelada()
    {
        // Arrange
        int pasajeroId = 20;
        var viaje = new Viaje
        {
            Id = 1,
            NumPlazasDisponibles = 2,
            Conductor = new Usuario { Id = 10 }
        };
        var reserva = new Reserva
        {
            Id = 8,
            Estado = EstadoReserva.Aceptada,
            NumPlazasReservadas = 2,
            Pasajero = new Usuario { Id = pasajeroId },
            Viaje = viaje
        };

        _reservaRepoMock.Setup(r => r.ReadAsync(8)).ReturnsAsync(reserva);

        // Act
        await _useCase.CancelarReservaAsync(8, pasajeroId);

        // Assert
        Assert.Equal(EstadoReserva.Cancelada, reserva.Estado);
        Assert.Equal(4, viaje.NumPlazasDisponibles); // 2 iniciales + 2 liberadas
        _viajeRepoMock.Verify(v => v.SaveAsync(viaje), Times.Once);
        _reservaRepoMock.Verify(r => r.SaveAsync(reserva), Times.Once);
    }

    [Fact]
    public async Task CancelarReserva_ReservaAceptada_QuitaAlPasajeroDelViaje()
    {
        var pasajero = new Usuario { Id = 20 };
        var viaje = new Viaje { Id = 1, NumPlazasDisponibles = 1, Conductor = new Usuario { Id = 10 } };
        viaje.Pasajero.Add(pasajero);
        pasajero.Viajespasajero.Add(viaje);

        var reserva = new Reserva
        {
            Id = 8, Estado = EstadoReserva.Aceptada, NumPlazasReservadas = 1, Pasajero = pasajero, Viaje = viaje
        };
        _reservaRepoMock.Setup(r => r.ReadAsync(8)).ReturnsAsync(reserva);

        await _useCase.CancelarReservaAsync(8, 20);

        Assert.Empty(viaje.Pasajero);
        Assert.Empty(pasajero.Viajespasajero);
        _usuarioRepoMock.Verify(u => u.SaveAsync(pasajero), Times.Once);
        // Se avisa al conductor
        _notificacionRepoMock.Verify(
            n => n.SaveAsync(It.Is<Notificacion>(x => x.UsuarioNotificado == viaje.Conductor)),
            Times.Once);
    }

    // Crea una reserva aceptada de 1 plaza con un pago ya cobrado por la pasarela simulada
    private static async Task<(Reserva reserva, Pago pago)> ReservaPagadaAsync()
    {
        var viaje = new Viaje { Id = 1, NumPlazasDisponibles = 0, Conductor = new Usuario { Id = 10 } };
        var reserva = new Reserva
        {
            Id = 8, Estado = EstadoReserva.Aceptada, NumPlazasReservadas = 1, Pasajero = new Usuario { Id = 20 }, Viaje = viaje
        };
        var pago = new Pago
        {
            Id = 30,
            Estado = EstadoPago.Completado,
            Monto = new Dinero { Moneda = EnumMoneda.EUR, Cantidad = 15 },
            Reserva = reserva
        };
        // La transacción se crea con OTRA instancia de pasarela (como pasaba entre peticiones web)
        pago.IdTransaccionPasarela = await new PasarelaPagoSimulada().RealizarPagoAsync(pago.Id, 15);
        reserva.Pago = pago;
        return (reserva, pago);
    }

    [Fact]
    public async Task CancelarReserva_PagadaYCancelaElConductor_ReembolsaElPago()
    {
        var (reserva, pago) = await ReservaPagadaAsync();
        _reservaRepoMock.Setup(r => r.ReadAsync(8)).ReturnsAsync(reserva);

        await _useCase.CancelarReservaAsync(8, 10); // cancela el conductor

        Assert.Equal(EstadoPago.Reembolsado, pago.Estado);
        Assert.Equal(EstadoReserva.Cancelada, reserva.Estado);
        _pagoRepoMock.Verify(p => p.SaveAsync(pago), Times.Once);
    }

    [Fact]
    public async Task CancelarReserva_PagadaYCancelaElPasajero_SoloSolicitaElReembolso()
    {
        // El conductor tiene la última palabra: no se devuelve el dinero automáticamente
        var (reserva, pago) = await ReservaPagadaAsync();
        _reservaRepoMock.Setup(r => r.ReadAsync(8)).ReturnsAsync(reserva);

        await _useCase.CancelarReservaAsync(8, 20); // cancela el pasajero

        Assert.Equal(EstadoPago.ReembolsoSolicitado, pago.Estado);
        Assert.Equal(EstadoReserva.Cancelada, reserva.Estado);
        _notificacionRepoMock.Verify(
            n => n.SaveAsync(It.Is<Notificacion>(x => x.UsuarioNotificado == reserva.Viaje.Conductor)),
            Times.Once);
    }

    [Fact]
    public async Task CancelarReserva_ConPagoPendiente_BorraElPago()
    {
        var viaje = new Viaje { Id = 1, NumPlazasDisponibles = 0, Conductor = new Usuario { Id = 10 } };
        var reserva = new Reserva
        {
            Id = 8, Estado = EstadoReserva.Aceptada, NumPlazasReservadas = 1, Pasajero = new Usuario { Id = 20 }, Viaje = viaje
        };
        var pago = new Pago
        {
            Id = 31,
            Estado = EstadoPago.Pendiente,
            Monto = new Dinero { Moneda = EnumMoneda.EUR, Cantidad = 15 },
            Reserva = reserva
        };
        reserva.Pago = pago;

        _reservaRepoMock.Setup(r => r.ReadAsync(8)).ReturnsAsync(reserva);

        await _useCase.CancelarReservaAsync(8, 10); // cancela el conductor

        Assert.Null(reserva.Pago);
        _pagoRepoMock.Verify(p => p.DeleteAsync(pago), Times.Once);
        // Se avisa al pasajero
        _notificacionRepoMock.Verify(
            n => n.SaveAsync(It.Is<Notificacion>(x => x.UsuarioNotificado == reserva.Pasajero)),
            Times.Once);
    }

    [Fact]
    public async Task CancelarReserva_OtroUsuario_LanzaModelException()
    {
        var viaje = new Viaje { Id = 1, Conductor = new Usuario { Id = 10 } };
        var reserva = new Reserva { Id = 8, Estado = EstadoReserva.Pendiente, Pasajero = new Usuario { Id = 20 }, Viaje = viaje };
        _reservaRepoMock.Setup(r => r.ReadAsync(8)).ReturnsAsync(reserva);

        await Assert.ThrowsAsync<ModelException>(() => _useCase.CancelarReservaAsync(8, 99));
        Assert.Equal(EstadoReserva.Pendiente, reserva.Estado);
    }

    [Fact]
    public async Task AceptarPasajero_ViajeGratuito_NoCreaPago()
    {
        var conductor = new Usuario { Id = 10 };
        var viaje = new Viaje
        {
            Id = 1,
            Estado = EstadoViaje.Publicado,
            NumPlazasDisponibles = 3,
            Conductor = conductor,
            Precio = new Dinero { Moneda = EnumMoneda.EUR, Cantidad = 0 }
        };
        var reserva = new Reserva
        {
            Id = 8, Estado = EstadoReserva.Pendiente, NumPlazasReservadas = 1, Pasajero = new Usuario { Id = 20 }, Viaje = viaje
        };
        _reservaRepoMock.Setup(r => r.ReadAsync(8)).ReturnsAsync(reserva);

        await _service.AceptarPasajeroAsync(8, 10);

        Assert.Equal(EstadoReserva.Aceptada, reserva.Estado);
        Assert.Null(reserva.Pago);
        _pagoRepoMock.Verify(p => p.SaveAsync(It.IsAny<Pago>()), Times.Never);
    }

    [Fact]
    public async Task AceptarPasajero_ViajeDePago_CreaPagoPendienteConElImporteTotal()
    {
        var viaje = new Viaje
        {
            Id = 1,
            Estado = EstadoViaje.Publicado,
            NumPlazasDisponibles = 3,
            Conductor = new Usuario { Id = 10 },
            Precio = new Dinero { Moneda = EnumMoneda.EUR, Cantidad = 7.5 }
        };
        var reserva = new Reserva
        {
            Id = 8, Estado = EstadoReserva.Pendiente, NumPlazasReservadas = 2, Pasajero = new Usuario { Id = 20 }, Viaje = viaje
        };
        _reservaRepoMock.Setup(r => r.ReadAsync(8)).ReturnsAsync(reserva);

        await _service.AceptarPasajeroAsync(8, 10);

        Assert.NotNull(reserva.Pago);
        Assert.Equal(EstadoPago.Pendiente, reserva.Pago!.Estado);
        Assert.Equal(15.0, reserva.Pago.Monto.Cantidad);
        Assert.Equal(1, viaje.NumPlazasDisponibles);
    }

    [Fact]
    public async Task SolicitarReserva_AvisaAlConductor()
    {
        var conductor = new Usuario { Id = 10 };
        var pasajero = new Usuario { Id = 20, NombreCompleto = "Ana" };
        var viaje = new Viaje { Id = 1, Estado = EstadoViaje.Publicado, NumPlazasDisponibles = 3, Conductor = conductor };

        _viajeRepoMock.Setup(v => v.ReadAsync(1)).ReturnsAsync(viaje);
        _usuarioRepoMock.Setup(u => u.ReadAsync(20)).ReturnsAsync(pasajero);
        _reservaRepoMock.Setup(r => r.ReadByViajeYPasajeroAsync(1, 20)).ReturnsAsync(new List<Reserva>());

        var reserva = await _service.SolicitarReservaAsync(1, 20, 2);

        Assert.Equal(EstadoReserva.Pendiente, reserva.Estado);
        _notificacionRepoMock.Verify(
            n => n.SaveAsync(It.Is<Notificacion>(x => x.UsuarioNotificado == conductor)),
            Times.Once);
    }
}
