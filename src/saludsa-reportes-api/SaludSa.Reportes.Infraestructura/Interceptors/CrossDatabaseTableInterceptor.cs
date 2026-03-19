using System.Data.Common;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Reportes.Infraestructura.Interceptors;

/// <summary>
/// Interceptor que reescribe referencias a tablas de LAKEHOUSE_NEXSA para apuntar a la base de datos
/// configurada, permitiendo consultas cross-database con Entity Framework Core.
/// </summary>
public class CrossDatabaseTableInterceptor : DbCommandInterceptor
{
    private const string TablaClientePlanProducto = "[dbo].[sl_asb_cliente_plan_producto]";
    private static readonly string[] TablasLakehouse =
    {
        "[dbo].[sl_asb_cliente_plan_producto]",
        "[dbo].[sl_asb_plan_detalle]",
        "[dbo].[sl_asb_plan_producto]",
        "[dbo].[sl_asb_producto]",
        "[dbo].[sl_asb_grupo_producto]",
        "[dbo].[sl_asb_empresa]",
        "[dbo].[sl_sad_usuario]",
        "[dbo].[sl_svo_zona_sucursal]",
        "[dbo].[sl_zonificacion_json]"
    };

    private readonly string _nombreLakehouse;

    /// <summary>
    /// Crea una instancia del interceptor.
    /// </summary>
    /// <param name="nombreBaseDatosLakehouseNexsa">Nombre de la BD (ej. LAKEHOUSE_NEXSA).</param>
    public CrossDatabaseTableInterceptor(string nombreBaseDatosLakehouseNexsa)
    {
        _nombreLakehouse = string.IsNullOrWhiteSpace(nombreBaseDatosLakehouseNexsa)
            ? "LAKEHOUSE_NEXSA"
            : nombreBaseDatosLakehouseNexsa.Trim();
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

        command.CommandText = ReescribirCommandTextSiAplicaTodas(command.CommandText, _nombreLakehouse);
    }

    /// <summary>
    /// Reescribe el CommandText reemplazando la tabla local por la referencia cross-database.
    /// Expuesto como internal para permitir pruebas unitarias (compatibilidad con sl_asb_cliente_plan_producto).
    /// </summary>
    internal static string ReescribirCommandTextSiAplica(string? commandText, string tablaCrossDatabase)
    {
        if (string.IsNullOrEmpty(commandText))
            return commandText ?? string.Empty;
        return commandText.Replace(TablaClientePlanProducto, tablaCrossDatabase);
    }

    /// <summary>
    /// Reescribe el CommandText reemplazando todas las tablas LAKEHOUSE por referencias cross-database.
    /// Expuesto como internal para permitir pruebas unitarias.
    /// </summary>
    internal static string ReescribirCommandTextSiAplicaTodas(string? commandText, string nombreLakehouse)
    {
        if (string.IsNullOrEmpty(commandText))
            return commandText ?? string.Empty;

        var resultado = commandText;
        foreach (var tablaLocal in TablasLakehouse)
        {
            var nombreTabla = tablaLocal.Replace("[dbo].[", string.Empty).Replace("]", string.Empty);
            var tablaCrossDatabase = $"[{nombreLakehouse}].[dbo].[{nombreTabla}]";
            resultado = resultado.Replace(tablaLocal, tablaCrossDatabase);
        }

        return resultado;
    }
}
