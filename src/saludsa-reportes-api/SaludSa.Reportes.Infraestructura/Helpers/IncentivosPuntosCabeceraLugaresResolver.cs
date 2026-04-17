using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Grpc.Core;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;

namespace Reportes.Infraestructura.Helpers;

/// <summary>
/// Resuelve identificadores de lugar a nombres legibles para la cabecera de Excel de incentivos por puntos (misma fuente que otros reportes: gRPC Usuarios).
/// </summary>
internal static class IncentivosPuntosCabeceraLugaresResolver
{
    /// <summary>
    /// Obtiene los nombres de lugar separados por coma; ante error de red o cliente no configurado deja el GUID.
    /// </summary>
    /// <param name="usuariosGrpc">Cliente gRPC de Usuarios.</param>
    /// <param name="idLugar">Identificadores de lugar en el mismo orden que el filtro.</param>
    /// <param name="logger">Logger de aplicación.</param>
    /// <param name="cancellationToken">Token de cancelación.</param>
    /// <returns>Texto para la fila "Lugares" de la cabecera, o <c>null</c> si no hay lugares.</returns>
    public static async Task<string?> ResolverTextoLugaresParaCabeceraAsync(
        IUsuariosGrpcClient usuariosGrpc,
        IReadOnlyList<string> idLugar,
        ILoggerPort logger,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(usuariosGrpc);
        ArgumentNullException.ThrowIfNull(logger);
        if (idLugar.Count == 0)
            return null;

        var tareas = new List<Task<string>>(idLugar.Count);
        foreach (var raw in idLugar)
        {
            var segmento = raw?.Trim() ?? string.Empty;
            tareas.Add(ResolverUnLugarAsync(usuariosGrpc, segmento, logger, cancellationToken));
        }

        var partes = await Task.WhenAll(tareas).ConfigureAwait(false);
        return string.Join(", ", partes);
    }

    private static async Task<string> ResolverUnLugarAsync(
        IUsuariosGrpcClient usuariosGrpc,
        string segmento,
        ILoggerPort logger,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(segmento, out var id) || id == Guid.Empty)
            return segmento;

        try
        {
            var dto = await usuariosGrpc.ObtenerLugarPorIdAsync(id, cancellationToken).ConfigureAwait(false);
            return string.IsNullOrWhiteSpace(dto.NombreLugar) ? id.ToString() : dto.NombreLugar;
        }
        catch (RpcException ex)
        {
            logger.Error("Exportación incentivos por puntos: error gRPC al resolver nombre de lugar por ID", ex);
            return id.ToString();
        }
        catch (NotSupportedException ex)
        {
            logger.Error("Exportación incentivos por puntos: cliente Usuarios no disponible al resolver lugar", ex);
            return id.ToString();
        }
    }
}
