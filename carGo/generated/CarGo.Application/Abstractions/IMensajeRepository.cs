using CarGo.Domain.Entities;

namespace CarGo.Application.Abstractions;

public interface IMensajeRepository : IRepository<Mensaje>
{
    Task<IReadOnlyList<Mensaje>> ReadFilterByViajeAsync(int p_viaje_oid);
}
