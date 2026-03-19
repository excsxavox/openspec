using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Reportes.Infraestructura.Interceptors;

/// <summary>
/// Interceptor que reescribe referencias a sl_asb_cliente_plan_producto para apuntar a la base de datos
/// configurada (LAKEHOUSE_NEXSA), permitiendo consultas cross-database con Entity Framework Core.
/// </summary>
public class CrossDatabaseTableInterceptor : DbCommandInterceptor
{
    private const string TablaLocal = "[dbo].[sl_asb_cliente_plan_producto]";
    private readonly string _tablaCrossDatabase;

    /// <summary>
    /// Crea una instancia del interceptor.
    /// </summary>
    /// <param name="nombreBaseDatosLakehouseNexsa">Nombre de la BD (ej. LAKEHOUSE_NEXSA).</param>
    public CrossDatabaseTableInterceptor(string nombreBaseDatosLakehouseNexsa)
    {
        var nombre = string.IsNullOrWhiteSpace(nombreBaseDatosLakehouseNexsa)
            ? "LAKEHOUSE_NEXSA"
            : nombreBaseDatosLakehouseNexsa.Trim();
        _tablaCrossDatabase = $"[{nombre}].[dbo].[sl_asb_cliente_plan_producto]";
    }

    /// <inheritdoc/>
    public override InterceptionResult<DbDataReader> ReaderExecuting(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result)
    {
        ReescribirCommandText(command);
        return result;
    }

    /// <inheritdoc/>
    public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
        DbCommand command,
        CommandEventData eventData,
        InterceptionResult<DbDataReader> result,
        CancellationToken cancellationToken = default)
    {
        ReescribirCommandText(command);
        return ValueTask.FromResult(result);
    }

    private void ReescribirCommandText(DbCommand command)
    {
        if (string.IsNullOrEmpty(command.CommandText))
            return;

        command.CommandText = ReescribirCommandTextSiAplica(command.CommandText, _tablaCrossDatabase);
    }

    /// <summary>
    /// Reescribe el CommandText reemplazando la tabla local por la referencia cross-database.
    /// Expuesto como internal para permitir pruebas unitarias.
    /// </summary>
    internal static string ReescribirCommandTextSiAplica(string? commandText, string tablaCrossDatabase)
    {
        if (string.IsNullOrEmpty(commandText))
            return commandText ?? string.Empty;
        return commandText.Replace(TablaLocal, tablaCrossDatabase);
    }
}
