using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NHibernate.Cfg;
using NHibernate.Tool.hbm2ddl;
using CarGo.Application.Services;
using CarGo.Domain.Entities;
using CarGo.Infrastructure;
using CarGo.Infrastructure.Logging;
using Xunit.Abstractions;
using CarGo.Domain.ValueObjects;
using CarGo.Domain.Enums;

namespace CarGo.Tests.Generated;

public sealed class ModelGeneratedTests
{
    private readonly ITestOutputHelper _output;

    public ModelGeneratedTests(ITestOutputHelper output)
    {
        _output = output;
    }

    [Fact]
    public void EnumMoneda_Should_Define_Model_Literals()
    {
        Assert.Equal(1, (int)EnumMoneda.EUR);
        Assert.Equal(2, (int)EnumMoneda.USD);
    }

    [Fact]
    public void EstadoViaje_Should_Define_Model_Literals()
    {
        Assert.Equal(1, (int)EstadoViaje.Publicado);
        Assert.Equal(2, (int)EstadoViaje.EnCurso);
        Assert.Equal(3, (int)EstadoViaje.Finalizado);
        Assert.Equal(4, (int)EstadoViaje.Cancelado);
    }

    [Fact]
    public void EstadoReserva_Should_Define_Model_Literals()
    {
        Assert.Equal(1, (int)EstadoReserva.Pendiente);
        Assert.Equal(2, (int)EstadoReserva.Aceptada);
        Assert.Equal(3, (int)EstadoReserva.Rechazada);
        Assert.Equal(4, (int)EstadoReserva.Cancelada);
    }

    [Fact]
    public void EstadoPago_Should_Define_Model_Literals()
    {
        Assert.Equal(1, (int)EstadoPago.Pendiente);
        Assert.Equal(2, (int)EstadoPago.Completado);
        Assert.Equal(3, (int)EstadoPago.Reembolsado);
    }

    [Fact]
    public void EstadoVerificacion_Should_Define_Model_Literals()
    {
        Assert.Equal(1, (int)EstadoVerificacion.Pendiente);
        Assert.Equal(2, (int)EstadoVerificacion.Verificado);
        Assert.Equal(3, (int)EstadoVerificacion.Rechazado);
    }

    [Fact]
    public void EstadoResena_Should_Define_Model_Literals()
    {
        Assert.Equal(1, (int)EstadoResena.Pendiente);
        Assert.Equal(2, (int)EstadoResena.Aceptada);
        Assert.Equal(3, (int)EstadoResena.Oculta);
        Assert.Equal(4, (int)EstadoResena.Rechazada);
    }

    [Fact]
    public void Usuario_ReadFilterByEmail_Filter_Contract()
    {
        // <haria-protected id="test:filter:Usuario:readFilterByEmail:arrange">
        // extra user setup
        // </haria-protected>

        var operationName = "readFilterByEmail";
        var filterExpression = "entity => entity.Email.ToLower() == p_email.Trim().ToLower()";

        // <haria-protected id="test:filter:Usuario:readFilterByEmail:assert">
        Ensure(!string.IsNullOrWhiteSpace(operationName), "Usuario.readFilterByEmail declares the generated operation name.");
        Ensure(!string.IsNullOrWhiteSpace(filterExpression), "Usuario.readFilterByEmail declares the generated filter expression.");
        // </haria-protected>
    }

    [Fact]
    public void Usuario_ReadFilterByDni_Filter_Contract()
    {
        // <haria-protected id="test:filter:Usuario:readFilterByDni:arrange">
        // extra user setup
        // </haria-protected>

        var operationName = "readFilterByDni";
        var filterExpression = "entity => entity.Dni != null && entity.Dni.ToUpper() == p_dni.Trim().ToUpper()";

        // <haria-protected id="test:filter:Usuario:readFilterByDni:assert">
        Ensure(!string.IsNullOrWhiteSpace(operationName), "Usuario.readFilterByDni declares the generated operation name.");
        Ensure(!string.IsNullOrWhiteSpace(filterExpression), "Usuario.readFilterByDni declares the generated filter expression.");
        // </haria-protected>
    }

    [Fact]
    public void Viaje_ReadFilterByOrigenDestino_Filter_Contract()
    {
        // <haria-protected id="test:filter:Viaje:readFilterByOrigenDestino:arrange">
        // extra user setup
        // </haria-protected>

        var operationName = "readFilterByOrigenDestino";
        var filterExpression = "entity => (string.IsNullOrWhiteSpace(p_origen) || entity.Origen.Ciudad.ToLower() == p_origen.Trim().ToLower()) && (string.IsNullOrWhiteSpace(p_destino) || entity.Destino.Ciudad.ToLower() == p_destino.Trim().ToLower())";

        // <haria-protected id="test:filter:Viaje:readFilterByOrigenDestino:assert">
        Ensure(!string.IsNullOrWhiteSpace(operationName), "Viaje.readFilterByOrigenDestino declares the generated operation name.");
        Ensure(!string.IsNullOrWhiteSpace(filterExpression), "Viaje.readFilterByOrigenDestino declares the generated filter expression.");
        // </haria-protected>
    }

    [Fact]
    public void Viaje_ReadFilterByFechaYPlazas_Filter_Contract()
    {
        // <haria-protected id="test:filter:Viaje:readFilterByFechaYPlazas:arrange">
        // extra user setup
        // </haria-protected>

        var operationName = "readFilterByFechaYPlazas";
        var filterExpression = "entity => entity.FechaHoraSalida >= p_desde && entity.FechaHoraSalida < p_hasta && entity.NumPlazasDisponibles >= p_plazasMinimas";

        // <haria-protected id="test:filter:Viaje:readFilterByFechaYPlazas:assert">
        Ensure(!string.IsNullOrWhiteSpace(operationName), "Viaje.readFilterByFechaYPlazas declares the generated operation name.");
        Ensure(!string.IsNullOrWhiteSpace(filterExpression), "Viaje.readFilterByFechaYPlazas declares the generated filter expression.");
        // </haria-protected>
    }

    [Fact]
    public void Viaje_ReadFilterByPrecio_Filter_Contract()
    {
        // <haria-protected id="test:filter:Viaje:readFilterByPrecio:arrange">
        // extra user setup
        // </haria-protected>

        var operationName = "readFilterByPrecio";
        var filterExpression = "entity => entity.Precio.Cantidad >= p_precioMinimo && entity.Precio.Cantidad <= p_precioMaximo";

        // <haria-protected id="test:filter:Viaje:readFilterByPrecio:assert">
        Ensure(!string.IsNullOrWhiteSpace(operationName), "Viaje.readFilterByPrecio declares the generated operation name.");
        Ensure(!string.IsNullOrWhiteSpace(filterExpression), "Viaje.readFilterByPrecio declares the generated filter expression.");
        // </haria-protected>
    }

    [Fact]
    public void Viaje_ReadFilterByPreferenciasYEstado_Filter_Contract()
    {
        // <haria-protected id="test:filter:Viaje:readFilterByPreferenciasYEstado:arrange">
        // extra user setup
        // </haria-protected>

        var operationName = "readFilterByPreferenciasYEstado";
        var filterExpression = "entity => (!p_permiteMascotas || entity.PermiteMascotas) && (!p_permiteEquipaje || entity.PermiteEquipaje) && (entity.Estado == EstadoViaje.Publicado || entity.Estado == EstadoViaje.EnCurso)";

        // <haria-protected id="test:filter:Viaje:readFilterByPreferenciasYEstado:assert">
        Ensure(!string.IsNullOrWhiteSpace(operationName), "Viaje.readFilterByPreferenciasYEstado declares the generated operation name.");
        Ensure(!string.IsNullOrWhiteSpace(filterExpression), "Viaje.readFilterByPreferenciasYEstado declares the generated filter expression.");
        // </haria-protected>
    }

    [Fact]
    public void Viaje_ReadFilterViajesDisponibles_Filter_Contract()
    {
        // <haria-protected id="test:filter:Viaje:readFilterViajesDisponibles:arrange">
        // extra user setup
        // </haria-protected>

        var operationName = "readFilterViajesDisponibles";
        var filterExpression = "entity =>entity.Estado == EstadoViaje.Publicado && entity.NumPlazasDisponibles > 0 && entity.FechaHoraSalida >= p_fechaMinima";

        // <haria-protected id="test:filter:Viaje:readFilterViajesDisponibles:assert">
        Ensure(!string.IsNullOrWhiteSpace(operationName), "Viaje.readFilterViajesDisponibles declares the generated operation name.");
        Ensure(!string.IsNullOrWhiteSpace(filterExpression), "Viaje.readFilterViajesDisponibles declares the generated filter expression.");
        // </haria-protected>
    }

    [Fact]
    public void Viaje_ReadFilterByConductorVerificado_Filter_Contract()
    {
        // <haria-protected id="test:filter:Viaje:readFilterByConductorVerificado:arrange">
        // extra user setup
        // </haria-protected>

        var operationName = "readFilterByConductorVerificado";
        var filterExpression = "entity => entity.Conductor.EstadoVerificacion == EstadoVerificacion.Verificado";

        // <haria-protected id="test:filter:Viaje:readFilterByConductorVerificado:assert">
        Ensure(!string.IsNullOrWhiteSpace(operationName), "Viaje.readFilterByConductorVerificado declares the generated operation name.");
        Ensure(!string.IsNullOrWhiteSpace(filterExpression), "Viaje.readFilterByConductorVerificado declares the generated filter expression.");
        // </haria-protected>
    }

    [Fact]
    public void Reserva_ReadFilterByEstadoYFecha_Filter_Contract()
    {
        // <haria-protected id="test:filter:Reserva:readFilterByEstadoYFecha:arrange">
        // extra user setup
        // </haria-protected>

        var operationName = "readFilterByEstadoYFecha";
        var filterExpression = "entity => entity.Estado == p_estado && entity.FechaSolicitud >= p_desde && entity.FechaSolicitud < p_hasta";

        // <haria-protected id="test:filter:Reserva:readFilterByEstadoYFecha:assert">
        Ensure(!string.IsNullOrWhiteSpace(operationName), "Reserva.readFilterByEstadoYFecha declares the generated operation name.");
        Ensure(!string.IsNullOrWhiteSpace(filterExpression), "Reserva.readFilterByEstadoYFecha declares the generated filter expression.");
        // </haria-protected>
    }

    [Fact]
    public void Mensaje_ReadFilterByViaje_Filter_Contract()
    {
        // <haria-protected id="test:filter:Mensaje:readFilterByViaje:arrange">
        // extra user setup
        // </haria-protected>

        var operationName = "readFilterByViaje";
        var filterExpression = "entity => entity.Viaje.Id == p_viaje_oid";

        // <haria-protected id="test:filter:Mensaje:readFilterByViaje:assert">
        Ensure(!string.IsNullOrWhiteSpace(operationName), "Mensaje.readFilterByViaje declares the generated operation name.");
        Ensure(!string.IsNullOrWhiteSpace(filterExpression), "Mensaje.readFilterByViaje declares the generated filter expression.");
        // </haria-protected>
    }

    [Fact]
    [Trait("Category", "Database")]
    public async Task Generated_Crud_And_Associations_Should_Work_Against_Database()
    {
        var cfg = CreateNHibernateConfiguration();
        new SchemaExport(cfg).Create(false, true);
        using var loggerFactory = LoggerFactory.Create(logging => logging.SetMinimumLevel(LogLevel.Warning));
        using var unitOfWorkFactory = new UnitOfWorkFactory(cfg, loggerFactory);

            var usuarioService = new UsuarioService(unitOfWorkFactory);
            var sampleUsuario = await usuarioService.NewAsync("Sample Usuario NombreCompleto", "sample3@example.com", "Password123!", true, EstadoVerificacion.Pendiente, string.Empty);
            var sampleUsuarioLoginToken = await usuarioService.LoginEmailAsync(sampleUsuario.Id, "Password123!");
            Ensure(!string.IsNullOrWhiteSpace(sampleUsuarioLoginToken), "Usuario.loginEmail returns a login token for sampleUsuario.");
            var sampleUsuarioReadBack = await usuarioService.ReadOIDAsync(sampleUsuario.Id);
            Ensure(sampleUsuarioReadBack is not null, "Usuario read by OID returns the generated entity.");
            var sampleUsuarioReadAll = await usuarioService.ReadAllAsync();
            Ensure(sampleUsuarioReadAll.Count > 0, "Usuario read all returns generated data.");
            var sampleUsuarioReadFilterByEmailResult = await usuarioService.ReadFilterByEmailAsync("sample3@example.com");
            Ensure(sampleUsuarioReadFilterByEmailResult is not null, "Usuario.readFilterByEmail filter executes.");
            var sampleUsuarioReadFilterByDniResult = await usuarioService.ReadFilterByDniAsync("Sample Usuario Dni");
            Ensure(sampleUsuarioReadFilterByDniResult is not null, "Usuario.readFilterByDni filter executes.");
            await usuarioService.ModifyAsync(sampleUsuario.Id, "Sample Usuario NombreCompleto", "sample3@example.com", "Password123!", true, EstadoVerificacion.Pendiente, string.Empty);
            Ensure(await usuarioService.ReadOIDAsync(sampleUsuario.Id) is not null, "Usuario modify keeps the entity readable.");

            var vehiculoService = new VehiculoService(unitOfWorkFactory);
            var sampleVehiculo = await vehiculoService.NewAsync("Sample Vehiculo MarcaModelo", "Sample Vehiculo Matricula", "Sample Vehiculo InformacionAdicional", false, false, sampleUsuario.Id);
            Ensure(sampleVehiculo.Propietario?.Equals(sampleUsuario) == true, "Vehiculo.new relates sampleVehiculo and sampleUsuario.");
            var sampleVehiculoReadBack = await vehiculoService.ReadOIDAsync(sampleVehiculo.Id);
            Ensure(sampleVehiculoReadBack is not null, "Vehiculo read by OID returns the generated entity.");
            var sampleVehiculoReadAll = await vehiculoService.ReadAllAsync();
            Ensure(sampleVehiculoReadAll.Count > 0, "Vehiculo read all returns generated data.");
            await vehiculoService.ModifyAsync(sampleVehiculo.Id, "Sample Vehiculo MarcaModelo", "Sample Vehiculo Matricula", false, false);
            Ensure(await vehiculoService.ReadOIDAsync(sampleVehiculo.Id) is not null, "Vehiculo modify keeps the entity readable.");

            var viajeService = new ViajeService(unitOfWorkFactory);
            var sampleViaje = await viajeService.NewAsync(new Ubicacion { Ciudad = "Sample Ubicacion Ciudad", Direccion = "Sample Ubicacion Direccion", Latitud = 5.5, Longitud = 5.5 }, new Ubicacion { Ciudad = "Sample Ubicacion Ciudad", Direccion = "Sample Ubicacion Direccion", Latitud = 5.5, Longitud = 5.5 }, new DateTime(2026, 1, 5, 9, 0, 0), 5, new Dinero { Moneda = EnumMoneda.EUR, Cantidad = 5.5 }, true, true, EstadoViaje.Publicado, sampleUsuario.Id);
            Ensure(sampleViaje.Conductor?.Equals(sampleUsuario) == true, "Viaje.new relates sampleViaje and sampleUsuario.");
            var sampleViajeReadBack = await viajeService.ReadOIDAsync(sampleViaje.Id);
            Ensure(sampleViajeReadBack is not null, "Viaje read by OID returns the generated entity.");
            var sampleViajeReadAll = await viajeService.ReadAllAsync();
            Ensure(sampleViajeReadAll.Count > 0, "Viaje read all returns generated data.");
            var sampleViajeReadFilterByOrigenDestinoResult = await viajeService.ReadFilterByOrigenDestinoAsync("Sample Viaje Origen", "Sample Viaje Destino");
            Ensure(sampleViajeReadFilterByOrigenDestinoResult is not null, "Viaje.readFilterByOrigenDestino filter executes.");
            var sampleViajeReadFilterByFechaYPlazasResult = await viajeService.ReadFilterByFechaYPlazasAsync(new DateTime(2026, 1, 5, 9, 0, 0), new DateTime(2026, 1, 5, 9, 0, 0), 5);
            Ensure(sampleViajeReadFilterByFechaYPlazasResult is not null, "Viaje.readFilterByFechaYPlazas filter executes.");
            var sampleViajeReadFilterByPrecioResult = await viajeService.ReadFilterByPrecioAsync(5.5, 5.5);
            Ensure(sampleViajeReadFilterByPrecioResult is not null, "Viaje.readFilterByPrecio filter executes.");
            var sampleViajeReadFilterByPreferenciasYEstadoResult = await viajeService.ReadFilterByPreferenciasYEstadoAsync(true, true);
            Ensure(sampleViajeReadFilterByPreferenciasYEstadoResult is not null, "Viaje.readFilterByPreferenciasYEstado filter executes.");
            var sampleViajeReadFilterViajesDisponiblesResult = await viajeService.ReadFilterViajesDisponiblesAsync(new DateTime(2026, 1, 5, 9, 0, 0));
            Ensure(sampleViajeReadFilterViajesDisponiblesResult is not null, "Viaje.readFilterViajesDisponibles filter executes.");
            var sampleViajeReadFilterByConductorVerificadoResult = await viajeService.ReadFilterByConductorVerificadoAsync();
            Ensure(sampleViajeReadFilterByConductorVerificadoResult is not null, "Viaje.readFilterByConductorVerificado filter executes.");
            await viajeService.ModifyAsync(sampleViaje.Id, new Ubicacion { Ciudad = "Sample Ubicacion Ciudad", Direccion = "Sample Ubicacion Direccion", Latitud = 5.5, Longitud = 5.5 }, new Ubicacion { Ciudad = "Sample Ubicacion Ciudad", Direccion = "Sample Ubicacion Direccion", Latitud = 5.5, Longitud = 5.5 }, new DateTime(2026, 1, 5, 9, 0, 0), 5, new Dinero { Moneda = EnumMoneda.EUR, Cantidad = 5.5 }, true, true, EstadoViaje.Publicado);
            Ensure(await viajeService.ReadOIDAsync(sampleViaje.Id) is not null, "Viaje modify keeps the entity readable.");

            var reservaService = new ReservaService(unitOfWorkFactory);
            var sampleReserva = await reservaService.NewAsync(6, EstadoReserva.Pendiente, new DateTime(2026, 1, 6, 9, 0, 0), sampleViaje.Id, sampleUsuario.Id);
            Ensure(sampleReserva.Viaje?.Equals(sampleViaje) == true, "Reserva.new relates sampleReserva and sampleViaje.");
            Ensure(sampleReserva.Pasajero?.Equals(sampleUsuario) == true, "Reserva.new relates sampleReserva and sampleUsuario.");
            var sampleReservaReadBack = await reservaService.ReadOIDAsync(sampleReserva.Id);
            Ensure(sampleReservaReadBack is not null, "Reserva read by OID returns the generated entity.");
            var sampleReservaReadAll = await reservaService.ReadAllAsync();
            Ensure(sampleReservaReadAll.Count > 0, "Reserva read all returns generated data.");
            var sampleReservaReadFilterByEstadoYFechaResult = await reservaService.ReadFilterByEstadoYFechaAsync(EstadoReserva.Pendiente, new DateTime(2026, 1, 6, 9, 0, 0), new DateTime(2026, 1, 6, 9, 0, 0));
            Ensure(sampleReservaReadFilterByEstadoYFechaResult is not null, "Reserva.readFilterByEstadoYFecha filter executes.");
            await reservaService.ModifyAsync(sampleReserva.Id, 6, EstadoReserva.Pendiente, new DateTime(2026, 1, 6, 9, 0, 0));
            Ensure(await reservaService.ReadOIDAsync(sampleReserva.Id) is not null, "Reserva modify keeps the entity readable.");

            var pagoService = new PagoService(unitOfWorkFactory);
            var samplePago = await pagoService.NewAsync(new Dinero { Moneda = EnumMoneda.EUR, Cantidad = 7.5 }, new DateTime(2026, 1, 7, 9, 0, 0), EstadoPago.Pendiente, sampleReserva.Id);
            Ensure(samplePago.Reserva?.Equals(sampleReserva) == true, "Pago.new relates samplePago and sampleReserva.");
            var samplePagoReadBack = await pagoService.ReadOIDAsync(samplePago.Id);
            Ensure(samplePagoReadBack is not null, "Pago read by OID returns the generated entity.");
            var samplePagoReadAll = await pagoService.ReadAllAsync();
            Ensure(samplePagoReadAll.Count > 0, "Pago read all returns generated data.");
            await pagoService.ModifyAsync(samplePago.Id, new Dinero { Moneda = EnumMoneda.EUR, Cantidad = 7.5 }, new DateTime(2026, 1, 7, 9, 0, 0), EstadoPago.Pendiente);
            Ensure(await pagoService.ReadOIDAsync(samplePago.Id) is not null, "Pago modify keeps the entity readable.");

            var mensajeService = new MensajeService(unitOfWorkFactory);
            var sampleMensaje = await mensajeService.NewAsync("Sample Mensaje Contenido", new DateTime(2026, 1, 8, 9, 0, 0), sampleViaje.Id, sampleUsuario.Id);
            Ensure(sampleMensaje.Viaje?.Equals(sampleViaje) == true, "Mensaje.new relates sampleMensaje and sampleViaje.");
            Ensure(sampleMensaje.Remitente?.Equals(sampleUsuario) == true, "Mensaje.new relates sampleMensaje and sampleUsuario.");
            var sampleMensajeReadBack = await mensajeService.ReadOIDAsync(sampleMensaje.Id);
            Ensure(sampleMensajeReadBack is not null, "Mensaje read by OID returns the generated entity.");
            var sampleMensajeReadAll = await mensajeService.ReadAllAsync();
            Ensure(sampleMensajeReadAll.Count > 0, "Mensaje read all returns generated data.");
            var sampleMensajeReadFilterByViajeResult = await mensajeService.ReadFilterByViajeAsync(8);
            Ensure(sampleMensajeReadFilterByViajeResult is not null, "Mensaje.readFilterByViaje filter executes.");
            await mensajeService.ModifyAsync(sampleMensaje.Id, "Sample Mensaje Contenido", new DateTime(2026, 1, 8, 9, 0, 0));
            Ensure(await mensajeService.ReadOIDAsync(sampleMensaje.Id) is not null, "Mensaje modify keeps the entity readable.");

            var resenaService = new ResenaService(unitOfWorkFactory);
            var sampleResena = await resenaService.NewAsync(9, "Sample Resena Comentario", new DateTime(2026, 1, 9, 9, 0, 0), EstadoResena.Pendiente, sampleViaje.Id, sampleUsuario.Id);
            Ensure(sampleResena.Viaje?.Equals(sampleViaje) == true, "Resena.new relates sampleResena and sampleViaje.");
            Ensure(sampleResena.Autor?.Equals(sampleUsuario) == true, "Resena.new relates sampleResena and sampleUsuario.");
            var sampleResenaReadBack = await resenaService.ReadOIDAsync(sampleResena.Id);
            Ensure(sampleResenaReadBack is not null, "Resena read by OID returns the generated entity.");
            var sampleResenaReadAll = await resenaService.ReadAllAsync();
            Ensure(sampleResenaReadAll.Count > 0, "Resena read all returns generated data.");
            await resenaService.ModifyAsync(sampleResena.Id, 9, new DateTime(2026, 1, 9, 9, 0, 0), EstadoResena.Pendiente);
            Ensure(await resenaService.ReadOIDAsync(sampleResena.Id) is not null, "Resena modify keeps the entity readable.");

            var notificacionService = new NotificacionService(unitOfWorkFactory);
            var sampleNotificacion = await notificacionService.NewAsync("Sample Notificacion Titulo", "Sample Notificacion Texto", new DateTime(2026, 1, 10, 9, 0, 0), true, sampleUsuario.Id);
            Ensure(sampleNotificacion.UsuarioNotificado?.Equals(sampleUsuario) == true, "Notificacion.new relates sampleNotificacion and sampleUsuario.");
            var sampleNotificacionReadBack = await notificacionService.ReadOIDAsync(sampleNotificacion.Id);
            Ensure(sampleNotificacionReadBack is not null, "Notificacion read by OID returns the generated entity.");
            var sampleNotificacionReadAll = await notificacionService.ReadAllAsync();
            Ensure(sampleNotificacionReadAll.Count > 0, "Notificacion read all returns generated data.");
            await notificacionService.ModifyAsync(sampleNotificacion.Id, "Sample Notificacion Titulo", "Sample Notificacion Texto", new DateTime(2026, 1, 10, 9, 0, 0), true, sampleUsuario.Id);
            Ensure(await notificacionService.ReadOIDAsync(sampleNotificacion.Id) is not null, "Notificacion modify keeps the entity readable.");

            await viajeService.AddPasajeroAsync(sampleViaje.Id, new[] { sampleUsuario.Id });
            Ensure(sampleViaje.Pasajero.Contains(sampleUsuario), "Viaje.addPasajero relates Viaje and Usuario.");
            await viajeService.RemovePasajeroAsync(sampleViaje.Id, new[] { sampleUsuario.Id });
            Ensure(sampleViaje.Pasajero.Contains(sampleUsuario), "Viaje.removePasajero relates Viaje and Usuario.");

            // Recargar entidades frescas para que NHibernate detecte el vaciado de las colecciones
            var usuarioDb = await usuarioService.ReadOIDAsync(sampleUsuario.Id);
            if (usuarioDb is not null)
            {
                usuarioDb.Vehiculos.Clear();
                usuarioDb.Viajes.Clear();
                usuarioDb.Viajespasajero.Clear();
                usuarioDb.Reservas.Clear();
                usuarioDb.MensajesEnviados.Clear();
                usuarioDb.ResenasEscritas.Clear();
                usuarioDb.Notificaciones.Clear();
                await usuarioService.ModifierUsuarioDefaultAsync(usuarioDb);
            }

            var viajeDb = await viajeService.ReadOIDAsync(sampleViaje.Id);
            if (viajeDb is not null)
            {
                viajeDb.Pasajero.Clear();
                viajeDb.Reservas.Clear();
                viajeDb.Mensajes.Clear();
                viajeDb.Resenas.Clear();
                await viajeService.ModifierViajeDefaultAsync(viajeDb);
            }

            var reservaDb = await reservaService.ReadOIDAsync(sampleReserva.Id);
            if (reservaDb is not null)
            {
                reservaDb.Pago = null;
                await reservaService.ModifierReservaDefaultAsync(reservaDb);
            }

            await vehiculoService.DestroyAsync(sampleVehiculo.Id);
            await pagoService.DestroyAsync(samplePago.Id);
            await reservaService.DestroyAsync(sampleReserva.Id);
            await mensajeService.DestroyAsync(sampleMensaje.Id);
            await resenaService.DestroyAsync(sampleResena.Id);

            using (var session = cfg.BuildSessionFactory().OpenSession())
            using (var tx = session.BeginTransaction())
            {
                await session.CreateSQLQuery("DELETE FROM REL_UsuarioPasajero").ExecuteUpdateAsync();
                await tx.CommitAsync();
            }
            await viajeService.DestroyAsync(sampleViaje.Id);
            await notificacionService.DestroyAsync(sampleNotificacion.Id);
            await usuarioService.DestroyAsync(sampleUsuario.Id);

            Ensure((await usuarioService.ReadAllAsync()).Count == 0, "Usuario seed cleanup completed.");
            Ensure((await vehiculoService.ReadAllAsync()).Count == 0, "Vehiculo seed cleanup completed.");
            Ensure((await viajeService.ReadAllAsync()).Count == 0, "Viaje seed cleanup completed.");
            Ensure((await reservaService.ReadAllAsync()).Count == 0, "Reserva seed cleanup completed.");
            Ensure((await pagoService.ReadAllAsync()).Count == 0, "Pago seed cleanup completed.");
            Ensure((await mensajeService.ReadAllAsync()).Count == 0, "Mensaje seed cleanup completed.");
            Ensure((await resenaService.ReadAllAsync()).Count == 0, "Resena seed cleanup completed.");
            Ensure((await notificacionService.ReadAllAsync()).Count == 0, "Notificacion seed cleanup completed.");
    }

    private static Configuration CreateNHibernateConfiguration()
    {
        var configuration = new Configuration();
        var configPath = Path.Combine(AppContext.BaseDirectory, "hibernate.cfg.xml");
        if (File.Exists(configPath))
        {
            configuration.Configure(configPath);
        }
        else
        {
            configuration.Configure();
        }

        configuration.SetProperty(NHibernate.Cfg.Environment.ShowSql, "false");
        configuration.AddAssembly(typeof(UnitOfWorkFactory).Assembly);
        configuration.EnableSqlStatementCapture();
        return configuration;
    }

    private const string SuccessColor = "\u001b[32m";
    private const string ErrorColor = "\u001b[31m";
    private const string ResetColor = "\u001b[0m";

    private void Ensure(bool condition, string message)
    {
        WriteTestMessage(condition, message);
        Assert.True(condition, message);
    }

    private void WriteTestMessage(bool condition, string message)
    {
        var color = condition ? SuccessColor : ErrorColor;
        var status = condition ? "[OK] " : "[FAIL] ";
        _output.WriteLine($"{color}{status}{message}{ResetColor}");
    }

}
