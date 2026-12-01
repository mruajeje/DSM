using CarGo.Application.Abstractions;
using CarGo.Application.Exceptions;
using CarGo.Domain.Entities;
using CarGo.Domain.Enums;

namespace CarGo.Application.Services;

public sealed partial class ReservaService : ServiceEntity<Reserva>
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IReservaRepository _repository;

    public ReservaService(IUnitOfWork unitOfWork)
        : this(unitOfWork, ownsUnitOfWork: false)
    {
    }

    public ReservaService(IUnitOfWorkFactory unitOfWorkFactory)
        : this(unitOfWorkFactory.Create(), ownsUnitOfWork: true)
    {
    }

    private ReservaService(IUnitOfWork unitOfWork, bool ownsUnitOfWork) : base(unitOfWork, unitOfWork.ReservaRepository, ownsUnitOfWork)
    {
        _unitOfWork = unitOfWork;
        _repository = unitOfWork.ReservaRepository;
    }

    public Task<Reserva> AddReservaDefaultAsync(Reserva entity) =>
        AddDefaultAsync(entity);

    public Task DeleteReservaDefaultAsync(int id) =>
        DeleteDefaultAsync(id);

    public Task<Reserva?> ReadOIDReservaDefaultAsync(int id) =>
        ReadOIDDefaultAsync(id);

    public Task<IReadOnlyList<Reserva>> ReadAllReservaDefaultAsync() =>
        ReadAllDefaultAsync();

    public Task<Reserva> ModifierReservaDefaultAsync(Reserva entity) =>
        ModifierDefaultAsync(entity);

    public async Task ApplyReservaRelationsAsync(Reserva entity, int? p_viaje_id, int? p_pasajero_id, int? p_pago_id)
    {
        if (p_viaje_id is null) throw new ModelException("Reserva.Viaje is required.");
        entity.Viaje = p_viaje_id is int selectedViaje
            ? await _unitOfWork.ViajeRepository.ReadAsync(selectedViaje) ?? throw new ModelException("Viaje not found for Reserva.Viaje.") : null!;
        if (p_pasajero_id is null) throw new ModelException("Reserva.Pasajero is required.");
        entity.Pasajero = p_pasajero_id is int selectedPasajero
            ? await _unitOfWork.UsuarioRepository.ReadAsync(selectedPasajero) ?? throw new ModelException("Usuario not found for Reserva.Pasajero.") : null!;
        var selectedPago = p_pago_id is int selectedPagoId
            ? await _unitOfWork.PagoRepository.ReadAsync(selectedPagoId) ?? throw new ModelException("Pago not found for Reserva.Pago.") : null;
        if (selectedPago is not null && selectedPago.Reserva is not null && !selectedPago.Reserva.Equals(entity))
            throw new ModelException("Pago.Reserva is already associated with another Reserva.");
        var previousPago = entity.Pago;
        if (previousPago is not null && !previousPago.Equals(selectedPago) && previousPago.Reserva?.Equals(entity) == true)
        {
            throw new ModelException("Pago.Reserva is required and cannot be detached.");
        }
        entity.Pago = selectedPago!;
        if (selectedPago is not null) selectedPago.Reserva = entity;
    }

    public async Task<Reserva> NewAsync(int p_numPlazasReservadas, EstadoReserva p_estado, DateTime p_fechaSolicitud, int p_viaje_oid, int p_pasajero_oid)
    {
        Viaje viajeEntity = await _unitOfWork.ViajeRepository.ReadAsync(p_viaje_oid)
            ?? throw new ModelException("Viaje not found for Reserva.Viaje.");

        Usuario pasajeroEntity = await _unitOfWork.UsuarioRepository.ReadAsync(p_pasajero_oid)
            ?? throw new ModelException("Usuario not found for Reserva.Pasajero.");

        Reserva entity = new Reserva
        {
            NumPlazasReservadas = p_numPlazasReservadas,
            Estado = p_estado,
            FechaSolicitud = p_fechaSolicitud,
            Viaje = viajeEntity,
            Pasajero = pasajeroEntity,
        };

        await _repository.SaveAsync(entity);
        return entity;
    }

    public async Task DestroyAsync(int p_oid)
    {
        Reserva entity = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Reserva not found.");
        await _repository.DeleteAsync(entity);
    }

    public async Task ModifyAsync(int p_oid, int p_numPlazasReservadas, EstadoReserva p_estado, DateTime p_fechaSolicitud)
    {
        Reserva entity = await _repository.ReadAsync(p_oid)
            ?? throw new ModelException("Reserva not found.");
        entity.NumPlazasReservadas = p_numPlazasReservadas;
        entity.Estado = p_estado;
        entity.FechaSolicitud = p_fechaSolicitud;
        await _repository.SaveAsync(entity);
    }

    public async Task<Reserva?> ReadOIDAsync(int p_oid)
    {
        return await _repository.ReadAsync(p_oid);
    }

    public async Task<IReadOnlyList<Reserva>> ReadAllAsync()
    {
        return await _repository.ReadAllAsync();
    }

    public async Task<IReadOnlyList<Reserva>> ReadFilterByEstadoYFechaAsync(EstadoReserva p_estado, DateTime p_desde, DateTime p_hasta)
    {
        return await _repository.ReadFilterByEstadoYFechaAsync(p_estado, p_desde, p_hasta);
    }

}
