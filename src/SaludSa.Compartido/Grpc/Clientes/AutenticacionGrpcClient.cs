using Grpc.Core;
using SaludSa.Autenticacion.Api.Grpc;
using SaludSa.Compartido.Aplicacion.DTOs;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Cliente gRPC wrapper para el servicio de autenticación (validación completa de acceso)
/// </summary>
public class AutenticacionGrpcClient
{
    private readonly AutenticacionGrpc.AutenticacionGrpcClient _grpcClient;
    private readonly ILoggerPort _logger;

    /// <summary>
    /// Constructor del cliente gRPC
    /// </summary>
    /// <param name="grpcClient">Cliente gRPC generado desde protobuf</param>
    /// <param name="logger">Logger para registro de eventos</param>
    public AutenticacionGrpcClient(
        AutenticacionGrpc.AutenticacionGrpcClient grpcClient,
        ILoggerPort logger)
    {
        _grpcClient = grpcClient ?? throw new ArgumentNullException(nameof(grpcClient));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Valida token, sesión activa y permisos en una sola llamada
    /// </summary>
    /// <param name="token">Token JWT completo</param>
    /// <param name="rutaApi">Ruta API a validar</param>
    /// <param name="metodoHttp">Método HTTP</param>
    /// <param name="cancellationToken">Token de cancelación</param>
    /// <returns>Resultado de la validación</returns>
    public async Task<ResultadoValidacionAcceso> ValidarAccesoAsync(
        string token,
        string rutaApi,
        string metodoHttp,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ValidarAccesoSolicitud
            {
                Token = token,
                RutaApi = rutaApi,
                MetodoHttp = metodoHttp ?? "GET"
            };

            var respuesta = await _grpcClient.ValidarAccesoAsync(
                solicitud,
                cancellationToken: cancellationToken);

            return new ResultadoValidacionAcceso
            {
                Permitido = respuesta.Permitido,
                Mensaje = respuesta.Mensaje,
                CodigoError = respuesta.CodigoError,
                IdUsuario = Guid.TryParse(respuesta.IdUsuario, out var idUsuario) ? idUsuario : null
            };
        }
        catch (RpcException ex)
        {
            _logger.Error(
                $"Error al validar acceso vía gRPC para ruta {rutaApi}",
                ex);
            
            return new ResultadoValidacionAcceso
            {
                Permitido = false,
                Mensaje = "Error al validar acceso",
                CodigoError = "ERROR_VALIDACION",
                IdUsuario = null
            };
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"Error inesperado al validar acceso vía gRPC para ruta {rutaApi}",
                ex);
            
            return new ResultadoValidacionAcceso
            {
                Permitido = false,
                Mensaje = "Error inesperado al validar acceso",
                CodigoError = "ERROR_INESPERADO",
                IdUsuario = null
            };
        }
    }
}
