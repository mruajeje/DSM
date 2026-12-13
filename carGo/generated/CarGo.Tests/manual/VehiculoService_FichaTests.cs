using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Application.Services;
using CarGo.Domain.Entities;

namespace CarGo.Tests.Services;

// Pruebas de las operaciones de la ficha del vehículo:
// actualizarFicha, marcarPrincipal y actualizarFoto.
public sealed class VehiculoService_FichaTests
{
    private const int DuenyoId = 1;
    private const int OtroUsuarioId = 2;

    // TEST 1: la ficha completa se guarda tal cual
    [Fact]
    public async Task ActualizarFicha_DatosValidos_GuardaLaFicha()
    {
        var ctx = CrearContexto();
        var revision = DateTime.Today.AddMonths(-3);

        await ctx.Service.ActualizarFichaAsync(10, 4, 2, true, 2019, 85000, " Blanco ", "Gasolina", revision, "Cambio de embrague en 2023");

        var coche = ctx.Coches[10];
        Assert.Equal(4, coche.NumPlazas);
        Assert.Equal(2, coche.NumMaletas);
        Assert.True(coche.AceptaViajesLargos);
        Assert.Equal(2019, coche.AnyoFabricacion);
        Assert.Equal(85000, coche.Kilometraje);
        Assert.Equal("Blanco", coche.Color);
        Assert.Equal("Gasolina", coche.Combustible);
        Assert.Equal(revision.Date, coche.FechaUltimaRevision);
        Assert.Equal("Cambio de embrague en 2023", coche.HistorialReparaciones);
        Assert.Equal(1, ctx.Repo.SaveCount);
    }

    // TEST 2: los valores "vacíos" se guardan como null
    [Fact]
    public async Task ActualizarFicha_SinDatosOpcionales_GuardaNull()
    {
        var ctx = CrearContexto();

        await ctx.Service.ActualizarFichaAsync(10, 0, 0, false, 0, 0, "", "  ", DateTime.MinValue, "");

        var coche = ctx.Coches[10];
        Assert.Null(coche.NumPlazas);
        Assert.Null(coche.AnyoFabricacion);
        Assert.Null(coche.Color);
        Assert.Null(coche.Combustible);
        Assert.Null(coche.FechaUltimaRevision);
        Assert.Null(coche.HistorialReparaciones);
    }

    // TEST 3: valores fuera de rango no se guardan
    [Theory]
    [InlineData(9, 2, 2019, 1000)]    // demasiadas plazas
    [InlineData(4, -1, 2019, 1000)]   // maletas negativas
    [InlineData(4, 2, 1900, 1000)]    // año demasiado antiguo
    [InlineData(4, 2, 2019, -5)]      // kilómetros negativos
    public async Task ActualizarFicha_ValoresFueraDeRango_LanzaError(int plazas, int maletas, int anyo, int km)
    {
        var ctx = CrearContexto();

        await Assert.ThrowsAsync<ModelException>(() =>
            ctx.Service.ActualizarFichaAsync(10, plazas, maletas, false, anyo, km, "", "", DateTime.MinValue, ""));

        Assert.Equal(0, ctx.Repo.SaveCount);
    }

    // TEST 4: la revisión no puede estar en el futuro
    [Fact]
    public async Task ActualizarFicha_RevisionFutura_LanzaError()
    {
        var ctx = CrearContexto();

        await Assert.ThrowsAsync<ModelException>(() =>
            ctx.Service.ActualizarFichaAsync(10, 4, 2, false, 2019, 1000, "", "", DateTime.Today.AddDays(5), ""));
    }

    // TEST 5: el vehículo tiene que existir
    [Fact]
    public async Task ActualizarFicha_VehiculoInexistente_LanzaError()
    {
        var ctx = CrearContexto();

        await Assert.ThrowsAsync<ModelException>(() =>
            ctx.Service.ActualizarFichaAsync(999, 4, 2, false, 2019, 1000, "", "", DateTime.MinValue, ""));
    }

    // TEST 6: al marcar un coche como principal, el anterior deja de serlo
    [Fact]
    public async Task MarcarPrincipal_DesmarcaElPrincipalAnterior()
    {
        var ctx = CrearContexto();
        ctx.Coches[10].EsPrincipal = true;

        await ctx.Service.MarcarPrincipalAsync(11, DuenyoId);

        Assert.True(ctx.Coches[11].EsPrincipal);
        Assert.False(ctx.Coches[10].EsPrincipal);
        // El coche de otro usuario no se toca
        Assert.True(ctx.Coches[20].EsPrincipal);
    }

    // TEST 7: nadie puede marcar como principal el coche de otro
    [Fact]
    public async Task MarcarPrincipal_UsuarioNoPropietario_LanzaError()
    {
        var ctx = CrearContexto();

        await Assert.ThrowsAsync<ModelException>(() =>
            ctx.Service.MarcarPrincipalAsync(10, OtroUsuarioId));

        Assert.False(ctx.Coches[10].EsPrincipal);
    }

    // TEST 8: la foto guarda su ruta
    [Fact]
    public async Task ActualizarFoto_GuardaLaRuta()
    {
        var ctx = CrearContexto();

        await ctx.Service.ActualizarFotoAsync(10, "/uploads/vehiculos/vehiculo_10.jpg");

        Assert.Equal("/uploads/vehiculos/vehiculo_10.jpg", ctx.Coches[10].Foto);
    }

    // CONTEXTO DE PRUEBAS: dos coches del dueño y uno de otro usuario
    private static Contexto CrearContexto()
    {
        var duenyo = new Usuario { Id = DuenyoId, NombreCompleto = "Dueño" };
        var otro = new Usuario { Id = OtroUsuarioId, NombreCompleto = "Otro" };

        var coches = new Dictionary<int, Vehiculo>
        {
            [10] = new Vehiculo { Id = 10, MarcaModelo = "Seat Ibiza", Matricula = "0000ABC", Propietario = duenyo },
            [11] = new Vehiculo { Id = 11, MarcaModelo = "Renault Clio", Matricula = "1111DEF", Propietario = duenyo },
            [20] = new Vehiculo { Id = 20, MarcaModelo = "Ford Focus", Matricula = "2222GHI", Propietario = otro, EsPrincipal = true },
        };

        var repo = new FakeVehiculoRepo(coches);
        return new Contexto(new VehiculoService(new FakeUnitOfWork(repo)), coches, repo);
    }

    private sealed record Contexto(VehiculoService Service, Dictionary<int, Vehiculo> Coches, FakeVehiculoRepo Repo);

    // REPOSITORIO FALSO DE VEHÍCULOS
    private sealed class FakeVehiculoRepo : IVehiculoRepository
    {
        private readonly Dictionary<int, Vehiculo> _items;
        public int SaveCount { get; private set; }

        public FakeVehiculoRepo(Dictionary<int, Vehiculo> items) => _items = items;

        public Task<IReadOnlyList<Vehiculo>> ReadAllAsync() =>
            Task.FromResult<IReadOnlyList<Vehiculo>>(_items.Values.ToList());

        public Task<Vehiculo?> ReadAsync(object id)
        {
            Vehiculo? vehiculo = null;
            if (id is int key) _items.TryGetValue(key, out vehiculo);
            return Task.FromResult(vehiculo);
        }

        public Task SaveAsync(Vehiculo entity)
        {
            _items[entity.Id] = entity;
            SaveCount++;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(Vehiculo entity)
        {
            _items.Remove(entity.Id);
            return Task.CompletedTask;
        }
    }

    // UNIT OF WORK FALSO
    private sealed class FakeUnitOfWork : IUnitOfWork
    {
        public FakeUnitOfWork(IVehiculoRepository vehiculoRepository) => VehiculoRepository = vehiculoRepository;

        public IVehiculoRepository VehiculoRepository { get; }
        public IUsuarioRepository UsuarioRepository => null!;
        public IViajeRepository ViajeRepository => null!;
        public IReservaRepository ReservaRepository => null!;
        public IPagoRepository PagoRepository => null!;
        public IMensajeRepository MensajeRepository => null!;
        public IResenaRepository ResenaRepository => null!;
        public INotificacionRepository NotificacionRepository => null!;
        public IHariaPasswordHasher PasswordHasher => null!;
        public IHariaTokenGenerator TokenGenerator => null!;

        public Task BeginTransactionAsync(string? businessOperation = null) => Task.CompletedTask;
        public Task CommitAsync() => Task.CompletedTask;
        public Task RollbackAsync() => Task.CompletedTask;
        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
