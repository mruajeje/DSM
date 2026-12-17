using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;
using CarGo.Domain.ValueObjects;
using CarGo.Domain.Enums;

namespace CarGo.Application.Services;

public sealed partial class ViajeService : ServiceEntity<Viaje>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IViajeRepository _repository;

    public ViajeService(IUnitOfWork unitOfWork)
        : this(unitOfWork, ownsUnitOfWork: false)
    {
    }

    public ViajeService(IUnitOfWorkFactory unitOfWorkFactory)
        : this(unitOfWorkFactory.Create(), ownsUnitOfWork: true)
    {
    }

    private ViajeService(IUnitOfWork unitOfWork, bool ownsUnitOfWork) : base(unitOfWork, unitOfWork.ViajeRepository, ownsUnitOfWork)
    {
        _unitOfWork = unitOfWork;
        _repository = unitOfWork.ViajeRepository;
    }

    public Task<Viaje> AddViajeDefaultAsync(Viaje entity) =>
        AddDefaultAsync(entity);

    public Task DeleteViajeDefaultAsync(int id) =>
        DeleteDefaultAsync(id);

    public Task<Viaje?> ReadOIDViajeDefaultAsync(int id) =>
        ReadOIDDefaultAsync(id);

    public Task<IReadOnlyList<Viaje>> ReadAllViajeDefaultAsync() =>
        ReadAllDefaultAsync();

    public Task<Viaje> ModifierViajeDefaultAsync(Viaje entity) =>
        ModifierDefaultAsync(entity);

    public async Task ApplyViajeRelationsAsync(Viaje entity, int? p_conductor_id)
    {
        if (p_conductor_id is null) throw new ModelException("Viaje.Conductor is required.");
        entity.Conductor = p_conductor_id is int selectedConductor
            ? await _unitOfWork.UsuarioRepository.ReadAsync(selectedConductor) ?? throw new ModelException("Usuario not found for Viaje.Conductor.") : null!;
    }

    public async Task<Viaje> NewAsync(Ubicacion p_origen, Ubicacion p_destino, DateTime p_fechaHoraSalida, int p_numPlazasDisponibles, Dinero p_precio, bool p_permiteMascotas, bool p_permiteEquipaje, EstadoViaje p_estado, int p_conductor_oid)
    {
        Usuario conductorEntity = await _unitOfWork.UsuarioRepository.ReadAsync(p_conductor_oid)
            ?? throw new ModelException("Usuario not found for Viaje.Conductor.");

        Viaje entity = new Viaje
        {
            Origen = p_origen,
            Destino = p_destino,
            FechaHoraSalida = p_fechaHoraSalida,
            NumPlazasDisponibles = p_numPlazasDisponibles,
            Precio = p_precio,
            PermiteMascotas = p_permiteMascotas,
            PermiteEquipaje = p_permiteEquipaje,
            Estado = p_estado,
            Conductor = conductorEntity,
        };

        await _repository.SaveAsync(entity);
        return entity;
    }

    public async Task DestroyAsync(int p_oid)
    {
        Viaje entity = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Viaje not found.");

        var tieneRegistrosAsociados =
            await _repository.HasRelatedRecordsAsync(p_oid);

        if (tieneRegistrosAsociados)
        {
            throw new ModelException(
                "No se puede eliminar el viaje porque tiene reservas, pasajeros, mensajes o reseñas asociados.");
        }

        await _repository.DeleteAsync(entity);
    }

    public async Task ModifyAsync(int p_oid, Ubicacion p_origen, Ubicacion p_destino, DateTime p_fechaHoraSalida, int p_numPlazasDisponibles, Dinero p_precio, bool p_permiteMascotas, bool p_permiteEquipaje, EstadoViaje p_estado)
    {
        Viaje entity = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Viaje not found.");
        entity.Origen = p_origen;
        entity.Destino = p_destino;
        entity.FechaHoraSalida = p_fechaHoraSalida;
        entity.NumPlazasDisponibles = p_numPlazasDisponibles;
        entity.Precio = p_precio;
        entity.PermiteMascotas = p_permiteMascotas;
        entity.PermiteEquipaje = p_permiteEquipaje;
        entity.Estado = p_estado;
        await _repository.SaveAsync(entity);
    }

    public async Task<Viaje?> ReadOIDAsync(int p_oid)
    {
        return await _repository.ReadAsync(p_oid);
    }

    public async Task<IReadOnlyList<Viaje>> ReadAllAsync()
    {
        return await _repository.ReadAllAsync();
    }

    public async Task AddPasajeroAsync(int p_oid, IReadOnlyList<int> p_usuario_oids)
    {
        Viaje entity = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Viaje not found.");
        entity.Pasajero ??= new List<Usuario>();
        foreach (var relatedId in p_usuario_oids)
        {
            Usuario relatedEntity = await _unitOfWork.UsuarioRepository.ReadAsync(relatedId)
                ?? throw new ModelException("Usuario not found for Viaje.Pasajero.");
            if (!entity.Pasajero.Contains(relatedEntity))
            {
                entity.Pasajero.Add(relatedEntity);
            }
            relatedEntity.Viajespasajero ??= new List<Viaje>();
            if (!relatedEntity.Viajespasajero.Contains(entity))
            {
                relatedEntity.Viajespasajero.Add(entity);
            }
            await _unitOfWork.UsuarioRepository.SaveAsync(relatedEntity);
        }
        await _repository.SaveAsync(entity);
    }

    public async Task RemovePasajeroAsync(int p_oid, IReadOnlyList<int> p_usuario_oids)
    {
        Viaje entity = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Viaje not found.");
        entity.Pasajero ??= new List<Usuario>();
        foreach (var relatedId in p_usuario_oids)
        {
            Usuario relatedEntity = await _unitOfWork.UsuarioRepository.ReadAsync(relatedId)
                ?? throw new ModelException("Usuario not found for Viaje.Pasajero.");
            if (!entity.Pasajero.Contains(relatedEntity))
            {
                entity.Pasajero.Add(relatedEntity);
            }
            relatedEntity.Viajespasajero ??= new List<Viaje>();
            if (!relatedEntity.Viajespasajero.Contains(entity))
            {
                relatedEntity.Viajespasajero.Add(entity);
            }
            await _unitOfWork.UsuarioRepository.SaveAsync(relatedEntity);
        }
        await _repository.SaveAsync(entity);
    }

    public async Task<IReadOnlyList<Viaje>> ReadFilterByOrigenDestinoAsync(string p_origen, string p_destino)
    {
        return await _repository.ReadFilterByOrigenDestinoAsync(p_origen, p_destino);
    }

    public async Task<IReadOnlyList<Viaje>> ReadFilterByFechaYPlazasAsync(DateTime p_desde, DateTime p_hasta, int p_plazasMinimas)
    {
        return await _repository.ReadFilterByFechaYPlazasAsync(p_desde, p_hasta, p_plazasMinimas);
    }

    public async Task<IReadOnlyList<Viaje>> ReadFilterByPrecioAsync(double p_precioMinimo, double p_precioMaximo)
    {
        return await _repository.ReadFilterByPrecioAsync(p_precioMinimo, p_precioMaximo);
    }

    public async Task<IReadOnlyList<Viaje>> ReadFilterByPreferenciasYEstadoAsync(bool p_permiteMascotas, bool p_permiteEquipaje)
    {
        return await _repository.ReadFilterByPreferenciasYEstadoAsync(p_permiteMascotas, p_permiteEquipaje);
    }

    public async Task<IReadOnlyList<Viaje>> ReadFilterViajesDisponiblesAsync(DateTime p_fechaMinima)
    {
        return await _repository.ReadFilterViajesDisponiblesAsync(p_fechaMinima);
    }

    public async Task<IReadOnlyList<Viaje>> ReadFilterByConductorVerificadoAsync()
    {
        return await _repository.ReadFilterByConductorVerificadoAsync();
    }

}
