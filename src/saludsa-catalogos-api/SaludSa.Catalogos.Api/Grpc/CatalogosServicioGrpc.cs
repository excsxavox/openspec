using Grpc.Core;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using System.Text.Json;

namespace SaludSa.Catalogos.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Catálogos
/// </summary>
public class CatalogosServicioGrpc : CatalogosGrpc.CatalogosGrpcBase
{
    private readonly IPrecargarCatalogosCasoDeUso _precargarCatalogos;
    private readonly IObtenerCatalogoPorClaveGrpcCasoDeUso _obtenerCatalogoGrpc;
    private readonly IObtenerCatalogoDetallesCasoDeUso _obtenerCatalogoDetalles;
    private readonly ILogger<CatalogosServicioGrpc> _logger;
    private readonly JsonSerializerOptions _opcionesJson;

    public CatalogosServicioGrpc(
        IPrecargarCatalogosCasoDeUso precargarCatalogos,
        IObtenerCatalogoPorClaveGrpcCasoDeUso obtenerCatalogoGrpc,
        IObtenerCatalogoDetallesCasoDeUso obtenerCatalogoDetalles,
        ILogger<CatalogosServicioGrpc> logger)
    {
        _precargarCatalogos = precargarCatalogos;
        _obtenerCatalogoGrpc = obtenerCatalogoGrpc;
        _obtenerCatalogoDetalles = obtenerCatalogoDetalles;
        _logger = logger;
        _opcionesJson = new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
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

    /// <summary>
    /// Obtiene un catálogo completo (maestro + detalles) por código
    /// </summary>
    public override async Task<CatalogoCompletoRespuesta> ObtenerCatalogoCompleto(
        ObtenerCatalogoCompletoSolicitud request,
        ServerCallContext context)
    {
        _logger.LogInformation("Solicitud gRPC: ObtenerCatalogoCompleto codigo={Codigo}, idEmpresa={IdEmpresa}",
            request.Codigo, request.IdEmpresa ?? "null");

        try
        {
            Guid? idEmpresaGuid = null;
            if (!string.IsNullOrWhiteSpace(request.IdEmpresa) && Guid.TryParse(request.IdEmpresa, out var guid))
            {
                idEmpresaGuid = guid;
            }

            var resultado = await _obtenerCatalogoDetalles.EjecutarAsync(
                request.Codigo,
                idEmpresaGuid,
                context.CancellationToken);

            if (!resultado.EsExitoso)
            {
                _logger.LogWarning("No se pudo obtener catálogo completo {Codigo}: {Mensaje}",
                    request.Codigo, resultado.Error);
                
                return new CatalogoCompletoRespuesta
                {
                    Exito = false,
                    Mensaje = resultado.Error ?? "Error desconocido",
                    DatosJson = string.Empty,
                    TotalDetalles = 0
                };
            }

            var datosJson = JsonSerializer.Serialize(resultado.Valor, _opcionesJson);

            _logger.LogInformation("Catálogo completo obtenido: {Codigo} con {Total} detalles. Maestro: {TieneMaestro}",
                request.Codigo, resultado.Valor?.TotalDetalles ?? 0, resultado.Valor?.Maestro != null ? "Sí" : "No");
            
            _logger.LogDebug("JSON serializado para catálogo {Codigo}: {Json}", request.Codigo, datosJson);

            return new CatalogoCompletoRespuesta
            {
                Exito = true,
                Mensaje = "Catálogo completo obtenido exitosamente",
                DatosJson = datosJson,
                TotalDetalles = resultado.Valor?.TotalDetalles ?? 0
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener catálogo completo gRPC: {Codigo}", request.Codigo);
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }
}


