using Grpc.Core;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Grpc.Perfil;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Obtiene nombres de perfil por lista de IDs vía gRPC (rpc <c>ObtenerNombresPorIds</c>).
/// </summary>
public sealed class ObtenerNombresPerfilesPorIdsGrpc : IObtenerNombresPerfilesPorIds
{
    private const string ClaveCantidadIds = "CantidadIds";

    private readonly PerfilGrpc.PerfilGrpcClient _client;
    private readonly ILoggerPort _loggerEventGrid;

    /// <summary>
    /// Inicializa el cliente batch de nombres de perfil.
    /// </summary>
    /// <param name="client">Cliente gRPC de Perfil.</param>
    /// <param name="loggerEventGrid">Logger estructurado.</param>
    public ObtenerNombresPerfilesPorIdsGrpc(
        PerfilGrpc.PerfilGrpcClient client,
        ILoggerPort loggerEventGrid)
    {
        _client = client ?? throw new ArgumentNullException(nameof(client));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyDictionary<Guid, string?>> ObtenerNombresPerfilesAsync(
        IReadOnlyCollection<Guid> idsPerfil,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(idsPerfil);

        var distintos = idsPerfil.Where(x => x != Guid.Empty).Distinct().ToList();
        if (distintos.Count == 0)
        {
            return new Dictionary<Guid, string?>();
        }

        try
        {
            var solicitud = new ObtenerNombresPerfilesPorIdsSolicitud();
            solicitud.IdsPerfil.AddRange(distintos.ConvertAll(g => g.ToString("D")));

            var respuesta = await _client
                .ObtenerNombresPorIdsAsync(solicitud, cancellationToken: cancellationToken)
                .ConfigureAwait(false);

            return ConstruirResultadoDesdeRespuesta(respuesta, distintos);
        }
        catch (RpcException ex)
        {
            return ManejarRpcExceptionObtenerNombres(ex, distintos);
        }
        catch (OperationCanceledException)
        {
            _loggerEventGrid.Debug(
                "Operación cancelada al obtener nombres de perfil en lote.",
                new Dictionary<string, string> { { ClaveCantidadIds, distintos.Count.ToString() } });
            return MapaConValoresNulos(distintos);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener nombres de perfil en lote vía gRPC.",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveCantidadIds, distintos.Count.ToString() },
                    { "TipoExcepcion", ex.GetType().Name }
                });
            return MapaConValoresNulos(distintos);
        }
    }

    private Dictionary<Guid, string?> ManejarRpcExceptionObtenerNombres(RpcException ex, List<Guid> distintos)
    {
        if (ex.StatusCode == StatusCode.NotFound)
        {
            _loggerEventGrid.Debug(
                "No se encontraron perfiles en lote (gRPC NotFound).",
                new Dictionary<string, string> { { ClaveCantidadIds, distintos.Count.ToString() } });
            return MapaConValoresNulos(distintos);
        }

        if (ex.StatusCode == StatusCode.DeadlineExceeded || ex.StatusCode == StatusCode.Cancelled)
        {
            _loggerEventGrid.Debug(
                "Timeout o cancelación al obtener nombres de perfil en lote.",
                new Dictionary<string, string>
                {
                    { ClaveCantidadIds, distintos.Count.ToString() },
                    { "StatusCode", ex.StatusCode.ToString() }
                });
            return MapaConValoresNulos(distintos);
        }

        _loggerEventGrid.Error(
            "Error gRPC al obtener nombres de perfil en lote.",
            ex,
            new Dictionary<string, string>
            {
                { ClaveCantidadIds, distintos.Count.ToString() },
                { "TipoExcepcion", ex.GetType().Name }
            });
        return MapaConValoresNulos(distintos);
    }

    private static Dictionary<Guid, string?> ConstruirResultadoDesdeRespuesta(
        ObtenerNombresPerfilesPorIdsRespuesta respuesta,
        List<Guid> distintos)
    {
        var desdeServidor = new Dictionary<Guid, string?>();
        foreach (var entrada in respuesta.Entradas)
        {
            if (!Guid.TryParse(entrada.IdPerfil, out var id))
            {
                continue;
            }

            desdeServidor[id] = string.IsNullOrWhiteSpace(entrada.NombrePerfil)
                ? null
                : entrada.NombrePerfil.Trim();
        }

        var resultado = new Dictionary<Guid, string?>(distintos.Count);
        foreach (var id in distintos)
        {
            resultado[id] = desdeServidor.TryGetValue(id, out var nombre) ? nombre : null;
        }

        return resultado;
    }

    private static Dictionary<Guid, string?> MapaConValoresNulos(List<Guid> distintos)
    {
        var resultado = new Dictionary<Guid, string?>(distintos.Count);
        foreach (var id in distintos)
        {
            resultado[id] = null;
        }

        return resultado;
    }
}
