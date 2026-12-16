using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Application.Services;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

namespace CarGo.Tests.Services;

// Pruebas del comprobante de matrícula: formato de la matrícula,
// subirComprobante (dueño) y verificarComprobante (administrador).
public sealed class VehiculoService_ComprobanteTests
{
    private const int DuenyoId = 1;
    private const int OtroId = 2;
    private const int AdminId = 3;
    private const int CocheId = 10;

    // ---------- Formato de la matrícula ----------
    [Theory]
    [InlineData("1234BCD")]
    [InlineData("1234 bcd")]
    [InlineData("1234-BCD")]
    [InlineData("A1234BC")]   // provincial antigua
    [InlineData("MU1234B")]
    public void EsMatriculaValida_FormatosEspanoles_True(string matricula) =>
        Assert.True(VehiculoService.EsMatriculaValida(matricula));

    [Theory]
    [InlineData("1234ABC")]   // las matrículas actuales no llevan vocales
    [InlineData("123BCD")]
    [InlineData("12345BCD")]
    [InlineData("")]
    [InlineData("Sample Vehiculo Matricula")]
    public void EsMatriculaValida_FormatosIncorrectos_False(string matricula) =>
        Assert.False(VehiculoService.EsMatriculaValida(matricula));

    [Fact]
    public void NormalizarMatricula_QuitaEspaciosYGuiones() =>
        Assert.Equal("1234BCD", VehiculoService.NormalizarMatricula(" 1234-bcd "));

    [Theory]
    [InlineData("1234bcd", "1234 BCD")]
    [InlineData("A-1234-BC", "A 1234 BC")]
    public void FormatearMatricula_SeparaNumerosYLetras(string entrada, string esperado) =>
        Assert.Equal(esperado, VehiculoService.FormatearMatricula(entrada));

    // ---------- Subir comprobante ----------
    [Fact]
    public async Task SubirComprobante_Duenyo_QuedaPendiente()
    {
        var ctx = CrearContexto();

        await ctx.Service.SubirComprobanteAsync(CocheId, DuenyoId, "comprobante_10.pdf");

        Assert.Equal("comprobante_10.pdf", ctx.Coche.ComprobanteMatricula);
        Assert.NotNull(ctx.Coche.FechaSubidaComprobante);
        Assert.Equal(EstadoVerificacion.Pendiente, VehiculoService.EstadoComprobante(ctx.Coche));
    }

    [Fact]
    public async Task SubirComprobante_OtroUsuario_LanzaError()
    {
        var ctx = CrearContexto();

        await Assert.ThrowsAsync<ModelException>(() =>
            ctx.Service.SubirComprobanteAsync(CocheId, OtroId, "comprobante.pdf"));
        Assert.Null(ctx.Coche.ComprobanteMatricula);
    }

    [Fact]
    public async Task SubirComprobante_MatriculaConFormatoIncorrecto_LanzaError()
    {
        var ctx = CrearContexto();
        ctx.Coche.Matricula = "XXXX";

        await Assert.ThrowsAsync<ModelException>(() =>
            ctx.Service.SubirComprobanteAsync(CocheId, DuenyoId, "comprobante.pdf"));
    }

    [Fact]
    public async Task SubirComprobante_TrasUnRechazo_BorraElMotivo()
    {
        var ctx = CrearContexto();
        ctx.Coche.ComprobanteMatricula = "viejo.pdf";
        ctx.Coche.FechaVerificacionComprobante = DateTime.Now;
        ctx.Coche.MotivoRechazoComprobante = "No se lee";

        await ctx.Service.SubirComprobanteAsync(CocheId, DuenyoId, "nuevo.pdf");

        Assert.Null(ctx.Coche.MotivoRechazoComprobante);
        Assert.Null(ctx.Coche.FechaVerificacionComprobante);
        Assert.Equal(EstadoVerificacion.Pendiente, VehiculoService.EstadoComprobante(ctx.Coche));
    }

    // ---------- Verificar comprobante ----------
    [Fact]
    public async Task VerificarComprobante_Aprobado_QuedaVerificadoYAvisaAlDuenyo()
    {
        var ctx = CrearContexto(conComprobante: true);

        await ctx.Service.VerificarComprobanteAsync(CocheId, AdminId, true, "");

        Assert.Equal(EstadoVerificacion.Verificado, VehiculoService.EstadoComprobante(ctx.Coche));
        var aviso = Assert.Single(ctx.Notificaciones);
        Assert.Equal(DuenyoId, aviso.UsuarioNotificado.Id);
        Assert.Equal("Matrícula verificada", aviso.Titulo);
        Assert.True(ctx.Uow.Committed);
    }

    [Fact]
    public async Task VerificarComprobante_RechazadoConMotivo_GuardaElMotivo()
    {
        var ctx = CrearContexto(conComprobante: true);

        await ctx.Service.VerificarComprobanteAsync(CocheId, AdminId, false, "La foto está borrosa");

        Assert.Equal(EstadoVerificacion.Rechazado, VehiculoService.EstadoComprobante(ctx.Coche));
        Assert.Equal("La foto está borrosa", ctx.Coche.MotivoRechazoComprobante);
        Assert.Contains("borrosa", Assert.Single(ctx.Notificaciones).Texto);
    }

    [Fact]
    public async Task VerificarComprobante_RechazoSinMotivo_LanzaError()
    {
        var ctx = CrearContexto(conComprobante: true);

        await Assert.ThrowsAsync<ModelException>(() =>
            ctx.Service.VerificarComprobanteAsync(CocheId, AdminId, false, "  "));
        Assert.Equal(EstadoVerificacion.Pendiente, VehiculoService.EstadoComprobante(ctx.Coche));
        Assert.True(ctx.Uow.RolledBack);
    }

    [Fact]
    public async Task VerificarComprobante_NoAdmin_LanzaError()
    {
        var ctx = CrearContexto(conComprobante: true);

        await Assert.ThrowsAsync<ModelException>(() =>
            ctx.Service.VerificarComprobanteAsync(CocheId, DuenyoId, true, ""));
        Assert.Empty(ctx.Notificaciones);
    }

    [Fact]
    public async Task VerificarComprobante_SinComprobante_LanzaError()
    {
        var ctx = CrearContexto();

        await Assert.ThrowsAsync<ModelException>(() =>
            ctx.Service.VerificarComprobanteAsync(CocheId, AdminId, true, ""));
    }

    [Fact]
    public async Task VerificarComprobante_YaRevisado_LanzaError()
    {
        var ctx = CrearContexto(conComprobante: true);
        await ctx.Service.VerificarComprobanteAsync(CocheId, AdminId, true, "");

        await Assert.ThrowsAsync<ModelException>(() =>
            ctx.Service.VerificarComprobanteAsync(CocheId, AdminId, false, "Otro motivo"));
    }

    // ---------- Contexto de pruebas ----------
    private static Contexto CrearContexto(bool conComprobante = false)
    {
        var usuarios = new FakeRepo<Usuario>(u => u.Id);
        var duenyo = new Usuario { Id = DuenyoId, NombreCompleto = "Dueño" };
        usuarios.Items[DuenyoId] = duenyo;
        usuarios.Items[OtroId] = new Usuario { Id = OtroId, NombreCompleto = "Otro" };
        usuarios.Items[AdminId] = new Usuario { Id = AdminId, NombreCompleto = "Admin", EsAdmin = true };

        var coche = new Vehiculo { Id = CocheId, MarcaModelo = "Seat Ibiza", Matricula = "1234 BCD", Propietario = duenyo };
        if (conComprobante)
        {
            coche.ComprobanteMatricula = "comprobante_10.pdf";
            coche.FechaSubidaComprobante = DateTime.Now.AddDays(-1);
        }
        var vehiculos = new FakeVehiculoRepo();
        vehiculos.Items[CocheId] = coche;

        var notificaciones = new FakeRepo<Notificacion>(n => n.Id);
        var uow = new FakeUnitOfWork(vehiculos, usuarios, notificaciones);
        return new Contexto(new VehiculoService(uow), coche, uow, notificaciones.Items.Values);
    }

    private sealed record Contexto(VehiculoService Service, Vehiculo Coche, FakeUnitOfWork Uow, IEnumerable<Notificacion> Notificaciones);

    private class FakeRepo<T> where T : class
    {
        private readonly Func<T, int> _id;
        private int _siguiente = 100;
        public Dictionary<int, T> Items { get; } = new();
        public FakeRepo(Func<T, int> id) => _id = id;

        public Task<IReadOnlyList<T>> ReadAllAsync() => Task.FromResult<IReadOnlyList<T>>(Items.Values.ToList());
        public Task<T?> ReadAsync(object id) =>
            Task.FromResult(id is int k && Items.TryGetValue(k, out var v) ? v : null);
        public Task SaveAsync(T entity)
        {
            var id = _id(entity);
            Items[id == 0 ? ++_siguiente : id] = entity;
            return Task.CompletedTask;
        }
        public Task DeleteAsync(T entity) { Items.Remove(_id(entity)); return Task.CompletedTask; }
    }

    private sealed class FakeVehiculoRepo : FakeRepo<Vehiculo>, IVehiculoRepository
    {
        public FakeVehiculoRepo() : base(v => v.Id) { }
    }

    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        private readonly FakeRepo<Usuario> _usuarios;
        private readonly FakeRepo<Notificacion> _notificaciones;
        public bool Committed { get; private set; }
        public bool RolledBack { get; private set; }

        public FakeUnitOfWork(IVehiculoRepository vehiculos, FakeRepo<Usuario> usuarios, FakeRepo<Notificacion> notificaciones)
        {
            VehiculoRepository = vehiculos;
            _usuarios = usuarios;
            _notificaciones = notificaciones;
        }

        public IVehiculoRepository VehiculoRepository { get; }
        public IUsuarioRepository UsuarioRepository => new UsuarioRepoAdapter(_usuarios);
        public INotificacionRepository NotificacionRepository => new NotificacionRepoAdapter(_notificaciones);
        public IViajeRepository ViajeRepository => null!;
        public IReservaRepository ReservaRepository => null!;
        public IPagoRepository PagoRepository => null!;
        public IMensajeRepository MensajeRepository => null!;
        public IResenaRepository ResenaRepository => null!;
        public IHariaPasswordHasher PasswordHasher => null!;
        public IHariaTokenGenerator TokenGenerator => null!;

        public Task BeginTransactionAsync(string? businessOperation = null) => Task.CompletedTask;
        public Task CommitAsync() { Committed = true; return Task.CompletedTask; }
        public Task RollbackAsync() { RolledBack = true; return Task.CompletedTask; }
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class UsuarioRepoAdapter : IUsuarioRepository
    {
        private readonly FakeRepo<Usuario> _r;
        public UsuarioRepoAdapter(FakeRepo<Usuario> r) => _r = r;
        public Task<IReadOnlyList<Usuario>> ReadAllAsync() => _r.ReadAllAsync();
        public Task<Usuario?> ReadAsync(object id) => _r.ReadAsync(id);
        public Task SaveAsync(Usuario entity) => _r.SaveAsync(entity);
        public Task DeleteAsync(Usuario entity) => _r.DeleteAsync(entity);
        public Task<IReadOnlyList<Usuario>> ReadFilterByEmailAsync(string p_email) => _r.ReadAllAsync();
        public Task<IReadOnlyList<Usuario>> ReadFilterByDniAsync(string p_dni) => _r.ReadAllAsync();
    }

    private sealed class NotificacionRepoAdapter : INotificacionRepository
    {
        private readonly FakeRepo<Notificacion> _r;
        public NotificacionRepoAdapter(FakeRepo<Notificacion> r) => _r = r;
        public Task<IReadOnlyList<Notificacion>> ReadAllAsync() => _r.ReadAllAsync();
        public Task<Notificacion?> ReadAsync(object id) => _r.ReadAsync(id);
        public Task SaveAsync(Notificacion entity) => _r.SaveAsync(entity);
        public Task DeleteAsync(Notificacion entity) => _r.DeleteAsync(entity);
    }
}
