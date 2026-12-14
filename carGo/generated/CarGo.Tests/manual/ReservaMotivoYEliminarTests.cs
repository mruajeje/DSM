using System.Threading.Tasks;
using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Application.Services;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;
using Moq;
using Xunit;

namespace CarGo.Tests.Manual;

// Pruebas del motivo de rechazo y de "Eliminar" (pantallas Mis reservas / Ver motivo).
public class ReservaMotivoYEliminarTests
{
    private readonly Mock<IUnitOfWork> _unitOfWorkMock = new();
    private readonly Mock<IReservaRepository> _reservaRepoMock = new();
    private readonly Mock<IPagoRepository> _pagoRepoMock = new();
    private readonly Mock<INotificacionRepository> _notificacionRepoMock = new();
    private readonly ReservaService _service;

    public ReservaMotivoYEliminarTests()
    {
        _unitOfWorkMock.Setup(u => u.ReservaRepository).Returns(_reservaRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.PagoRepository).Returns(_pagoRepoMock.Object);
        _unitOfWorkMock.Setup(u => u.NotificacionRepository).Returns(_notificacionRepoMock.Object);
        _service = new ReservaService(_unitOfWorkMock.Object);
    }

    private Reserva ReservaPendiente()
    {
        var reserva = new Reserva
        {
            Id = 5,
            Estado = EstadoReserva.Pendiente,
            Viaje = new Viaje { Id = 1, Conductor = new Usuario { Id = 10 } },
            Pasajero = new Usuario { Id = 20 }
        };
        _reservaRepoMock.Setup(r => r.ReadAsync(5)).ReturnsAsync(reserva);
        return reserva;
    }

    [Fact]
    public async Task RechazarPasajero_ConMotivo_LoGuardaSinEspaciosYLoIncluyeEnElAviso()
    {
        var reserva = ReservaPendiente();

        await _service.RechazarPasajeroAsync(5, 10, "  Ya no quedan plazas.  ");

        Assert.Equal("Ya no quedan plazas.", reserva.MotivoRechazo);
        _notificacionRepoMock.Verify(
            n => n.SaveAsync(It.Is<Notificacion>(x => x.Texto.Contains("Ya no quedan plazas."))),
            Times.Once);
    }

    [Fact]
    public async Task RechazarPasajero_MotivoSoloEspacios_GuardaNull()
    {
        var reserva = ReservaPendiente();

        await _service.RechazarPasajeroAsync(5, 10, "   ");

        Assert.Null(reserva.MotivoRechazo);
        Assert.Equal(EstadoReserva.Rechazada, reserva.Estado);
    }

    [Fact]
    public async Task RechazarPasajero_MotivoDemasiadoLargo_LanzaModelExceptionYNoRechaza()
    {
        var reserva = ReservaPendiente();

        await Assert.ThrowsAsync<ModelException>(
            () => _service.RechazarPasajeroAsync(5, 10, new string('a', ReservaService.MaxMotivoRechazo + 1)));

        Assert.Equal(EstadoReserva.Pendiente, reserva.Estado);
    }

    [Fact]
    public async Task EliminarReservaPasajero_Rechazada_LaBorra()
    {
        var reserva = ReservaPendiente();
        reserva.Estado = EstadoReserva.Rechazada;

        await _service.EliminarReservaPasajeroAsync(5, 20);

        _reservaRepoMock.Verify(r => r.DeleteAsync(reserva), Times.Once);
    }

    [Fact]
    public async Task EliminarReservaPasajero_CanceladaConPagoReembolsado_BorraTambienElPago()
    {
        var reserva = ReservaPendiente();
        reserva.Estado = EstadoReserva.Cancelada;
        var pago = new Pago { Id = 7, Estado = EstadoPago.Reembolsado, Reserva = reserva };
        reserva.Pago = pago;

        await _service.EliminarReservaPasajeroAsync(5, 20);

        _pagoRepoMock.Verify(p => p.DeleteAsync(pago), Times.Once);
        _reservaRepoMock.Verify(r => r.DeleteAsync(reserva), Times.Once);
    }

    [Fact]
    public async Task EliminarReservaPasajero_ReservaAceptada_LanzaModelException()
    {
        var reserva = ReservaPendiente();
        reserva.Estado = EstadoReserva.Aceptada;

        await Assert.ThrowsAsync<ModelException>(() => _service.EliminarReservaPasajeroAsync(5, 20));
        _reservaRepoMock.Verify(r => r.DeleteAsync(It.IsAny<Reserva>()), Times.Never);
    }

    [Fact]
    public async Task EliminarReservaPasajero_OtroUsuario_LanzaModelException()
    {
        var reserva = ReservaPendiente();
        reserva.Estado = EstadoReserva.Rechazada;

        await Assert.ThrowsAsync<ModelException>(() => _service.EliminarReservaPasajeroAsync(5, 99));
    }
}
