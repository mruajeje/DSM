using System.Collections.Concurrent;
using CarGo.Application.Abstractions;

namespace CarGo.Infrastructure.Services;

public sealed class PasarelaPagoSimulada : IPasarelaPago
{
    // Prefijo de los identificadores que genera esta pasarela.
    public const string PrefijoTransaccion = "SIM-";

    // Guarda las transacciones y si siguen siendo reembolsables.
    // Es estático para que todas las instancias compartan los mismos datos:
    // antes cada petición web creaba una pasarela nueva y vacía, y por eso
    // el reembolso nunca encontraba la transacción que se había pagado.
    private static readonly ConcurrentDictionary<string, bool> _transacciones = new();

    public Task<string> RealizarPagoAsync(int pagoId, double cantidad)
    {
        if (pagoId <= 0)
            throw new ArgumentException("El identificador del pago no es válido.");

        if (!double.IsFinite(cantidad) || cantidad <= 0)
            throw new ArgumentException("El importe debe ser positivo y válido.");

        // Generamos un identificador único para la transacción.
        string idTransaccion = $"{PrefijoTransaccion}{Guid.NewGuid():N}";

        _transacciones.TryAdd(idTransaccion, true);

        return Task.FromResult(idTransaccion);
    }

    public Task ReembolsarPagoAsync(string idTransaccion)
    {
        if (string.IsNullOrWhiteSpace(idTransaccion))
            throw new ArgumentException("El identificador de transacción no es válido.");

        // Si la aplicación se ha reiniciado, la memoria está vacía aunque la transacción
        // exista en la base de datos. Como la pasarela es simulada, aceptamos cualquier
        // transacción que haya generado ella misma (prefijo SIM-). El caso de uso ya impide
        // reembolsar dos veces porque comprueba que el pago esté en estado Completado.
        if (!_transacciones.ContainsKey(idTransaccion))
        {
            if (!idTransaccion.StartsWith(PrefijoTransaccion, StringComparison.Ordinal))
                throw new InvalidOperationException("La transacción no existe.");

            _transacciones.TryAdd(idTransaccion, true);
        }

        // Evita que dos peticiones reembolsen simultáneamente la misma transacción.
        if (!_transacciones.TryUpdate(idTransaccion, false, true))
            throw new InvalidOperationException(
                "La transacción ya ha sido reembolsada.");

        return Task.CompletedTask;
    }
}
