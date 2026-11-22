using FederacionTiroOlimpicoEntity;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;
using System.Data;

namespace FederacionTiroOlimpicoMaui.Services;

// Para las reglas del tipo «comprobar y luego guardar» (inscripción única, puesto libre...):
// en aislamiento serializable otro equipo no puede colarse entre la comprobación y el guardado.
internal static class Transaccion
{
    private const int MaximoIntentos = 8;

    public static async Task<T> EjecutarAsync<T>(FederacionTiroOlimpicoContexto contexto, Func<Task<T>> operacion)
    {
        for (var intento = 1; ; intento++)
        {
            try
            {
                contexto.ChangeTracker.Clear();
                await using var transaccion = await contexto.Database.BeginTransactionAsync(IsolationLevel.Serializable);
                var resultado = await operacion();
                await transaccion.CommitAsync();
                return resultado;
            }
            catch (Exception ex) when (intento < MaximoIntentos && EsConflicto(ex))
            {
                // MySQL ha deshecho una de las transacciones en conflicto: se repite
                await Task.Delay(Random.Shared.Next(10, 40 * intento));
            }
        }
    }

    public static bool EsConflicto(Exception? ex)
    {
        for (; ex is not null; ex = ex.InnerException)
        {
            if (ex is MySqlException { ErrorCode: MySqlErrorCode.LockDeadlock or MySqlErrorCode.LockWaitTimeout })
                return true;
        }

        return false;
    }
}
