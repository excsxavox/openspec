using Grpc.Core;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using System.Text.Json;
using System.Collections.Generic;

namespace SaludSa.Catalogos.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Catálogos
/// </summary>
public class CatalogosServicioGrpc : CatalogosGrpc.CatalogosGrpcBase
{
    private static readonly JsonSerializerOptions JsonOptionsCamelCase = new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = false
    };

    private readonly IPrecargarCatalogosCasoDeUso _precargarCatalogos;
    private readonly IObtenerCatalogoPorClaveGrpcCasoDeUso _obtenerCatalogoGrpc;
    private readonly IObtenerCatalogoDetallesCasoDeUso _obtenerCatalogoDetalles;
    private readonly ILoggerPort _loggerEventGrid;

    public CatalogosServicioGrpc(
        IPrecargarCatalogosCasoDeUso precargarCatalogos,
        IObtenerCatalogoPorClaveGrpcCasoDeUso obtenerCatalogoGrpc,
        IObtenerCatalogoDetallesCasoDeUso obtenerCatalogoDetalles,
        ILoggerPort loggerEventGrid)
    {
        _precargarCatalogos = precargarCatalogos;
        _obtenerCatalogoGrpc = obtenerCatalogoGrpc;
        _obtenerCatalogoDetalles = obtenerCatalogoDetalles;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
    }

    /// <summary>
    /// Precarga todos los catálogos de Affinity en Redis
    /// </summary>
    public override async Task<PrecargarRespuesta> PrecargarCatalogos(
        PrecargarSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var resultado = await _precargarCatalogos.EjecutarAsync(new object(), context.CancellationToken);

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
            _loggerEventGrid.Error(
                "Error en precarga gRPC",
                ex,
                new Dictionary<string, string>());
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
            _loggerEventGrid.Error(
                "Error al obtener catálogo gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { "TipoCatalogo", request.TipoCatalogo },
                    { "Id", request.Id.ToString() }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }

    /// <summary>
    /// Obtiene un catálogo maestro con detalles por código (ej: TIPOS_IDENTIFICACION)
    /// </summary>
    public override async Task<CatalogoRespuesta> ObtenerCatalogoPorCodigo(
        ObtenerCatalogoPorCodigoSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.CodigoCatalogo))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "El código del catálogo es requerido"));
            }

            Guid? idCompania = null;
            if (!string.IsNullOrWhiteSpace(request.IdEmpresa))
            {
                if (!Guid.TryParse(request.IdEmpresa, out var idCompaniaParsed))
                {
                    throw new RpcException(new Status(StatusCode.InvalidArgument, "El IdCompania no es un GUID válido"));
                }
                idCompania = idCompaniaParsed;
            }

            var resultado = await _obtenerCatalogoDetalles.EjecutarAsync(
                request.CodigoCatalogo,
                idCompania,
                context.CancellationToken);

            if (!resultado.EsExitoso)
            {
                throw new RpcException(new Status(StatusCode.NotFound, resultado.Error ?? "Catálogo no encontrado"));
            }

            // Serializar el catálogo completo a JSON
            var catalogoCompleto = resultado.Valor!;
            var datosJson = JsonSerializer.Serialize(catalogoCompleto, JsonOptionsCamelCase);

            return new CatalogoRespuesta
            {
                Exito = true,
                Mensaje = $"Catálogo '{request.CodigoCatalogo}' obtenido exitosamente",
                DatosJson = datosJson,
                TotalRegistros = catalogoCompleto.TotalDetalles
            };
        }
        catch (RpcException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener catálogo por código gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { "Codigo", request.CodigoCatalogo },
                    { "IdCompania", request.IdEmpresa ?? string.Empty }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }
}


