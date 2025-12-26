using Grpc.Core;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;

namespace SaludSa.Catalogos.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Catálogos
/// </summary>
public class CatalogosServicioGrpc : CatalogosGrpc.CatalogosGrpcBase
{
    private readonly IPrecargarCatalogosCasoDeUso _precargarCatalogos;
    private readonly IObtenerCatalogoPorClaveGrpcCasoDeUso _obtenerCatalogoGrpc;
    private readonly ILogger<CatalogosServicioGrpc> _logger;

    public CatalogosServicioGrpc(
        IPrecargarCatalogosCasoDeUso precargarCatalogos,
        IObtenerCatalogoPorClaveGrpcCasoDeUso obtenerCatalogoGrpc,
        ILogger<CatalogosServicioGrpc> logger)
    {
        _precargarCatalogos = precargarCatalogos;
        _obtenerCatalogoGrpc = obtenerCatalogoGrpc;
        _logger = logger;
    }

    /// <summary>
    /// Precarga todos los catálogos de Affinity en Redis
    /// </summary>
    public override async Task<PrecargarRespuesta> PrecargarCatalogos(
        PrecargarSolicitud request,
        ServerCallContext context)
    {
        _logger.LogInformation("Solicitud gRPC: PrecargarCatalogos");

        try
        {
            var resultado = await _precargarCatalogos.EjecutarAsync(new object(), context.CancellationToken);

            _logger.LogInformation("Precarga gRPC completada: {Cantidad} catálogos", resultado.CatalogosActualizados);

            return new PrecargarRespuesta
            {
                Exito = true,
                Mensaje = $"Precarga completada: {resultado.CatalogosActualizados} catálogos actualizados",
                CatalogosActualizados = resultado.CatalogosActualizados,
                Catalogos = { resultado.Catalogos },
                FechaPrecarga = resultado.FechaPrecarga.ToString("o")
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error en precarga gRPC");
            throw new RpcException(new Status(StatusCode.Internal, $"Error al precargar catálogos: {ex.Message}"));
        }
    }

    /// <summary>
    /// Obtiene un catálogo específico desde Redis
    /// </summary>
    public override async Task<CatalogoRespuesta> ObtenerCatalogo(
        ObtenerCatalogoSolicitud request,
        ServerCallContext context)
    {
        _logger.LogInformation("Solicitud gRPC: ObtenerCatalogo tipo={Tipo}, id={Id}", 
            request.TipoCatalogo, request.Id);

        try
        {
            var resultado = await _obtenerCatalogoGrpc.EjecutarAsync(
                new ObtenerCatalogoPorClaveGrpcRequest(request.TipoCatalogo, request.Id),
                context.CancellationToken);

            if (!resultado.Exitoso)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, resultado.Error ?? "Error desconocido"));
            }

            return new CatalogoRespuesta
            {
                Exito = resultado.Exitoso,
                Mensaje = resultado.Mensaje ?? string.Empty,
                DatosJson = resultado.DatosJson ?? string.Empty,
                TotalRegistros = resultado.TotalRegistros
            };
        }
        catch (RpcException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener catálogo gRPC");
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }
}


