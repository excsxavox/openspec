using Grpc.Core;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using System.Text.Json;
using System.Collections.Generic;
using System.Text.Json.Serialization;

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
    private readonly IObtenerPlanesConPreciosCasoDeUso _obtenerPlanesConPrecios;
    private readonly IRegistrarPersonaCasoDeUso _registrarPersona;
    private readonly IRegistrarPropiedadCasoDeUso _registrarPropiedad;
    private readonly ILoggerPort _loggerEventGrid;

    public CatalogosServicioGrpc(
        IPrecargarCatalogosCasoDeUso precargarCatalogos,
        IObtenerCatalogoPorClaveGrpcCasoDeUso obtenerCatalogoGrpc,
        IObtenerCatalogoDetallesCasoDeUso obtenerCatalogoDetalles,
        IObtenerPlanesConPreciosCasoDeUso obtenerPlanesConPrecios,
        IRegistrarPersonaCasoDeUso registrarPersona,
        IRegistrarPropiedadCasoDeUso registrarPropiedad,
        ILoggerPort loggerEventGrid)
    {
        _precargarCatalogos = precargarCatalogos;
        _obtenerCatalogoGrpc = obtenerCatalogoGrpc;
        _obtenerCatalogoDetalles = obtenerCatalogoDetalles;
        _obtenerPlanesConPrecios = obtenerPlanesConPrecios;
        _registrarPersona = registrarPersona ?? throw new ArgumentNullException(nameof(registrarPersona));
        _registrarPropiedad = registrarPropiedad ?? throw new ArgumentNullException(nameof(registrarPropiedad));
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

    /// <summary>
    /// Obtiene planes con precios organizados jerárquicamente
    /// </summary>
    public override async Task<CatalogoRespuesta> ObtenerPlanesConPrecios(
        ObtenerPlanesConPreciosSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (request.IdSponsor <= 0)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "El IdSponsor debe ser mayor a 0"));
            }

            var planesRequest = new ObtenerPlanesConPreciosRequest(
                IdSponsor: request.IdSponsor,
                IdGruposProducto: request.IdGruposProducto?.ToList(),
                Periodicidad: string.IsNullOrWhiteSpace(request.Periodicidad) ? null : request.Periodicidad,
                TipoIdentificacion: request.TipoIdentificacion == 0 ? null : request.TipoIdentificacion
            );

            var resultado = await _obtenerPlanesConPrecios.EjecutarAsync(planesRequest, context.CancellationToken);

            if (!resultado.Exitoso)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, resultado.MensajeError ?? "Error al obtener planes con precios"));
            }

            var datosJson = JsonSerializer.Serialize(resultado.Data, JsonOptionsCamelCase);

            return new CatalogoRespuesta
            {
                Exito = true,
                Mensaje = "Planes con precios obtenidos exitosamente",
                DatosJson = datosJson,
                TotalRegistros = resultado.Data?.TotalPlanesUnicos ?? 0
            };
        }
        catch (RpcException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener planes con precios gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { "IdSponsor", request.IdSponsor.ToString() },
                    { "IdGruposProducto", request.IdGruposProducto != null ? string.Join(",", request.IdGruposProducto) : string.Empty },
                    { "Periodicidad", request.Periodicidad ?? string.Empty },
                    { "TipoIdentificacion", request.TipoIdentificacion.ToString() }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }

    /// <summary>
    /// Registra una persona/venta en Affinity
    /// </summary>
    public override async Task<CatalogoRespuesta> RegistrarPersona(
        RegistrarPersonaSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.DatosJson))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "El JSON de datos es requerido"));
            }

            var registrarPersonaRequest = JsonSerializer.Deserialize<RegistrarPersonaRequest>(
                request.DatosJson,
                JsonOptionsCamelCase);

            if (registrarPersonaRequest == null)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "No se pudo deserializar el request"));
            }

            var resultado = await _registrarPersona.EjecutarAsync(registrarPersonaRequest, context.CancellationToken);

            if (!resultado.Exitoso)
            {
                throw new RpcException(
                    new Status(StatusCode.Internal, resultado.MensajeError ?? "Error al registrar persona"));
            }

            var datosJson = JsonSerializer.Serialize(resultado.Data, JsonOptionsCamelCase);

            return new CatalogoRespuesta
            {
                Exito = true,
                Mensaje = "Persona registrada exitosamente",
                DatosJson = datosJson,
                TotalRegistros = resultado.Data != null ? 1 : 0
            };
        }
        catch (RpcException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al registrar persona gRPC",
                ex,
                new Dictionary<string, string>());
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }

    /// <summary>
    /// Registra una propiedad/venta en Affinity
    /// </summary>
    public override async Task<CatalogoRespuesta> RegistrarPropiedad(
        RegistrarPropiedadSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.DatosJson))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "El JSON de datos es requerido"));
            }

            var registrarPropiedadRequest = JsonSerializer.Deserialize<RegistrarPropiedadRequest>(
                request.DatosJson,
                JsonOptionsCamelCase);

            if (registrarPropiedadRequest == null)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, "No se pudo deserializar el request"));
            }

            var resultado = await _registrarPropiedad.EjecutarAsync(registrarPropiedadRequest, context.CancellationToken);

            if (!resultado.Exitoso)
            {
                throw new RpcException(
                    new Status(StatusCode.Internal, resultado.MensajeError ?? "Error al registrar propiedad"));
            }

            var datosJson = JsonSerializer.Serialize(resultado.Data, JsonOptionsCamelCase);

            return new CatalogoRespuesta
            {
                Exito = true,
                Mensaje = "Propiedad registrada exitosamente",
                DatosJson = datosJson,
                TotalRegistros = resultado.Data != null ? 1 : 0
            };
        }
        catch (RpcException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al registrar propiedad gRPC",
                ex,
                new Dictionary<string, string>());
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }
}


