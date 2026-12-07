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

    private static PagoUseCase CrearUseCase(Pago pago, IPasarelaPago pasarela)
    {
        var repo = new Mock<IPagoRepository>();
        repo.Setup(r => r.ReadAsync(pago.Id)).ReturnsAsync(pago);

        var unitOfWork = new Mock<IUnitOfWork>();
        unitOfWork.Setup(u => u.PagoRepository).Returns(repo.Object);

        var utils = new Mock<IUnitOfWorkUtils>();
        utils.Setup(u => u.GetService<IPasarelaPago>()).Returns(pasarela);

        return new PagoUseCase(unitOfWork.Object, utils.Object);
    }
}
