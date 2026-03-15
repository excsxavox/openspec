using Grpc.Core;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Puertos;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Catalogos.Api.Grpc.Dependencias;
using System.Text.Json;
using System.Collections.Generic;
using System.Text.Json.Serialization;
using RegistrarPersonaResultado = SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.Contratos.RegistrarPersonaResultado;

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

    private static readonly JsonSerializerOptions JsonOptionsSnakeCase = new JsonSerializerOptions
    {
        PropertyNamingPolicy = null, // No usar policy, solo [JsonPropertyName] attributes
        DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull,
        WriteIndented = false
    };

    private readonly DependenciasCasosDeUsoCatalogos _casosDeUso;
    private readonly ILoggerPort _loggerEventGrid;

    public CatalogosServicioGrpc(
        DependenciasCasosDeUsoCatalogos casosDeUso,
        ILoggerPort loggerEventGrid)
    {
        _casosDeUso = casosDeUso ?? throw new ArgumentNullException(nameof(casosDeUso));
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
            var resultado = await _casosDeUso.PrecargarCatalogos.EjecutarAsync(new object(), context.CancellationToken);

            return new PrecargarRespuesta
            {
                Exito = true,
                Mensaje = $"Precarga completada: {resultado.CatalogosActualizados} catálogos actualizados",
                CatalogosActualizados = resultado.CatalogosActualizados,
                Catalogos = { resultado.Catalogos },
                FechaPrecarga = resultado.FechaPrecarga.ToString("o")
            };
        }
        catch (RpcException)
        {
            throw;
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
            var resultado = await _casosDeUso.ObtenerCatalogoGrpc.EjecutarAsync(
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

            var resultado = await _casosDeUso.ObtenerCatalogoDetalles.EjecutarAsync(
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
                TipoIdentificacion: request.TipoIdentificacion == 0 ? null : request.TipoIdentificacion,
                SoloActivos: true
            );

            var resultado = await _casosDeUso.ObtenerPlanesConPrecios.EjecutarAsync(planesRequest, context.CancellationToken);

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

            var resultado = await _casosDeUso.RegistrarPersona.EjecutarAsync(registrarPersonaRequest, context.CancellationToken);

            if (!resultado.Exitoso)
            {
                var mensajeErrorFinal = ObtenerMensajeErrorFinal(resultado, registrarPersonaRequest.Identificacion);
                throw new RpcException(new Status(StatusCode.Internal, mensajeErrorFinal));
            }

            var datosJson = JsonSerializer.Serialize(resultado.Data, JsonOptionsSnakeCase);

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
            var mensajeError = !string.IsNullOrWhiteSpace(ex.Message)
                ? $"Error: {ex.Message}"
                : $"Error: {ex.GetType().Name}";
            _loggerEventGrid.Error(
                "Error al registrar persona gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { "Mensaje", ex.Message ?? "N/A" },
                    { "InnerException", ex.InnerException?.Message ?? "N/A" }
                });
            throw new RpcException(new Status(StatusCode.Internal, mensajeError));
        }
    }

    private string ObtenerMensajeErrorFinal(RegistrarPersonaResultado resultado, string? identificacion)
    {
        var mensajeError = resultado.MensajeError ?? "Error al registrar persona";
        
        if (!string.IsNullOrWhiteSpace(resultado.JsonRespuesta))
        {
            _loggerEventGrid.Error(
                "Error al registrar persona en Affinity",
                null,
                new Dictionary<string, string>
                {
                    { "MensajeError", mensajeError },
                    { "JsonRespuesta", resultado.JsonRespuesta.Length > 2000 
                        ? string.Concat(resultado.JsonRespuesta.AsSpan(0, 2000), "...") 
                        : resultado.JsonRespuesta },
                    { "Identificacion", identificacion ?? "N/A" }
                });
            
            if (mensajeError == resultado.MensajeError)
            {
                return resultado.JsonRespuesta;
            }
        }
        
        return mensajeError;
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

            var resultado = await _casosDeUso.RegistrarPropiedad.EjecutarAsync(registrarPropiedadRequest, context.CancellationToken);

            if (!resultado.Exitoso)
            {
                var mensajeGrpc = resultado.MensajeError ?? "Error al registrar propiedad";
                if (resultado.Errores != null && resultado.Errores.Count > 0)
                    mensajeGrpc = $"{mensajeGrpc} | Detalles: {string.Join("; ", resultado.Errores)}";
                throw new RpcException(new Status(StatusCode.Internal, mensajeGrpc));
            }

            var datosJson = JsonSerializer.Serialize(resultado.Data, JsonOptionsSnakeCase);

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
            var mensaje = $"Error: {ex.Message}";
            if (ex.InnerException != null)
                mensaje += $" | Inner: {ex.InnerException.Message}";
            _loggerEventGrid.Error(
                "Error al registrar propiedad gRPC",
                ex,
                new Dictionary<string, string> { { "Mensaje", ex.Message } });
            throw new RpcException(new Status(StatusCode.Internal, mensaje));
        }
    }

    /// <summary>
    /// Obtiene las plantillas HTML de certificado desde Affinity
    /// </summary>
    public override async Task<CatalogoRespuesta> ObtenerPlantillasCertificado(
        ObtenerPlantillasCertificadoSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var obtenerPlantillasRequest = new ObtenerPlantillasCertificadoRequest(
                request.ClientTypeId,
                request.PlanId,
                request.PaymentTypeId);

            var resultado = await _casosDeUso.ObtenerPlantillasCertificado.EjecutarAsync(obtenerPlantillasRequest, context.CancellationToken);

            if (!resultado.Exitoso)
            {
                throw new RpcException(
                    new Status(StatusCode.Internal, resultado.MensajeError ?? "Error al obtener plantillas de certificado"));
            }

            // Serializar las plantillas como JSON array
            var datosJson = JsonSerializer.Serialize(resultado.PlantillasHtml ?? new List<string>(), JsonOptionsCamelCase);

            return new CatalogoRespuesta
            {
                Exito = true,
                Mensaje = "Plantillas de certificado obtenidas exitosamente",
                DatosJson = datosJson,
                TotalRegistros = resultado.PlantillasHtml?.Count ?? 0
            };
        }
        catch (RpcException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener plantillas de certificado gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { "ClientTypeId", request.ClientTypeId.ToString() },
                    { "PlanId", request.PlanId.ToString() },
                    { "PaymentTypeId", request.PaymentTypeId.ToString() }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }

    /// <summary>
    /// Obtiene un detalle de catálogo por IdCatalogoDetalles.
    /// </summary>
    public override async Task<ObtenerCatalogoDetallePorIdRespuesta> ObtenerCatalogoDetallePorId(
        ObtenerCatalogoDetallePorIdSolicitud request,
        ServerCallContext context)
    {
        try
        {
            if (string.IsNullOrWhiteSpace(request.IdCatalogoDetalles) || !Guid.TryParse(request.IdCatalogoDetalles, out var id))
            {
                return new ObtenerCatalogoDetallePorIdRespuesta
                {
                    Exito = false,
                    Mensaje = "IdCatalogoDetalles debe ser un GUID válido"
                };
            }

            var resultado = await _casosDeUso.ObtenerCatalogoDetallePorId.EjecutarAsync(id, context.CancellationToken);
            if (!resultado.EsExitoso)
            {
                return new ObtenerCatalogoDetallePorIdRespuesta
                {
                    Exito = false,
                    Mensaje = resultado.Error ?? "Error al obtener el detalle"
                };
            }

            var datosJson = resultado.Valor != null
                ? JsonSerializer.Serialize(resultado.Valor, JsonOptionsCamelCase)
                : string.Empty;

            return new ObtenerCatalogoDetallePorIdRespuesta
            {
                Exito = true,
                Mensaje = resultado.Valor != null ? "Detalle obtenido" : "Detalle no encontrado",
                DatosJson = datosJson
            };
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener detalle por id gRPC",
                ex,
                new Dictionary<string, string> { { "IdCatalogoDetalles", request.IdCatalogoDetalles ?? string.Empty } });
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }
}


