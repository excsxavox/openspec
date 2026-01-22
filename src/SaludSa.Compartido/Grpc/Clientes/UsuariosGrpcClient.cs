using Grpc.Core;
using SaludSa.Compartido.Grpc.Usuarios;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementación del cliente gRPC para consumir el servicio de Usuarios
/// Actúa como adaptador puro: traduce llamadas gRPC a DTOs sin lógica de negocio
/// </summary>
public class UsuariosGrpcClient : IUsuariosGrpcClient
{
    private readonly UsuariosGrpc.UsuariosGrpcClient _cliente;
    private readonly ILoggerPort _loggerEventGrid;

    public UsuariosGrpcClient(
        UsuariosGrpc.UsuariosGrpcClient cliente,
        ILoggerPort loggerEventGrid)
    {
        _cliente = cliente ?? throw new ArgumentNullException(nameof(cliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <inheritdoc />
    public async Task<(int? IdAffinity, bool Encontrado)> ObtenerIdAffinityPorCompaniaAsync(
        Guid idCompania,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ObtenerIdAffinityPorCompaniaSolicitud
            {
                IdCompania = idCompania.ToString()
            };

            var respuesta = await _cliente.ObtenerIdAffinityPorCompaniaAsync(
                solicitud,
                cancellationToken: cancellationToken);

            // Convertir 0 a null (gRPC no acepta null en int32)
            int? idAffinity = respuesta.IdAffinity == 0 ? null : respuesta.IdAffinity;

            return (idAffinity, respuesta.Encontrado);
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener IdAffinity por compañía",
                ex,
                new Dictionary<string, string>
                {
                    { "IdCompania", idCompania.ToString() },
                    { "StatusCode", ex.StatusCode.ToString() },
                    { "StatusDetail", ex.Status.Detail ?? string.Empty }
                });
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al obtener IdAffinity por compañía",
                ex,
                new Dictionary<string, string>
                {
                    { "IdCompania", idCompania.ToString() }
                });
            throw;
        }
    }
}
