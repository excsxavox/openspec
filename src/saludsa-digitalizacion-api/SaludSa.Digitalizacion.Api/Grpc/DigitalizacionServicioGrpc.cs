using Google.Protobuf;
using Grpc.Core;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Contratos;
using SaludSa.Digitalizacion.Nucleo.BlobStorage.Aplicacion.Puertos;
using SaludSa.Compartido.Logging.Abstractions;

namespace SaludSa.Digitalizacion.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Digitalización
/// </summary>
public class DigitalizacionServicioGrpc : BlobStorageGrpc.BlobStorageGrpcBase
{
    private const string ErrorDesconocido = "Error desconocido";
    private const string LogKeyContenedor = "Contenedor";
    private const string LogKeyNombreBlob = "NombreBlob";
    private const string LogKeyGrpcStatusCode = "GrpcStatusCode";
    private const string LogKeyGrpcDetail = "GrpcDetail";
    private const string LogKeyNombreCarpetaRaiz = "NombreCarpetaRaiz";
    
    private readonly ICrearBlobCasoDeUso _crearBlob;
    private readonly IEliminarBlobCasoDeUso _eliminarBlob;
    private readonly IReemplazarBlobCasoDeUso _reemplazarBlob;
    private readonly IObtenerBlobCasoDeUso _obtenerBlob;
    private readonly ICrearEstructuraCarpetasDigitalizacionCasoDeUso _crearEstructuraCarpetasDigitalizacion;
    private readonly IMoverBlobDigitalizacionCasoDeUso _moverBlobDigitalizacion;
    private readonly ILoggerPort _logger;

    public DigitalizacionServicioGrpc(
        ICrearBlobCasoDeUso crearBlob,
        IEliminarBlobCasoDeUso eliminarBlob,
        IReemplazarBlobCasoDeUso reemplazarBlob,
        IObtenerBlobCasoDeUso obtenerBlob,
        ICrearEstructuraCarpetasDigitalizacionCasoDeUso crearEstructuraCarpetasDigitalizacion,
        IMoverBlobDigitalizacionCasoDeUso moverBlobDigitalizacion,
        ILoggerPort logger)
    {
        _crearBlob = crearBlob ?? throw new ArgumentNullException(nameof(crearBlob));
        _eliminarBlob = eliminarBlob ?? throw new ArgumentNullException(nameof(eliminarBlob));
        _reemplazarBlob = reemplazarBlob ?? throw new ArgumentNullException(nameof(reemplazarBlob));
        _obtenerBlob = obtenerBlob ?? throw new ArgumentNullException(nameof(obtenerBlob));
        _crearEstructuraCarpetasDigitalizacion = crearEstructuraCarpetasDigitalizacion ?? throw new ArgumentNullException(nameof(crearEstructuraCarpetasDigitalizacion));
        _moverBlobDigitalizacion = moverBlobDigitalizacion ?? throw new ArgumentNullException(nameof(moverBlobDigitalizacion));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public override async Task<BlobRespuesta> CrearBlob(
        CrearBlobSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var dto = new CrearBlobDto
            {
                Contenedor = request.Contenedor,
                NombreBlob = request.NombreBlob,
                Contenido = request.Contenido.ToByteArray(),
                TipoContenido = string.IsNullOrWhiteSpace(request.TipoContenido) ? null : request.TipoContenido,
                Metadatos = request.Metadatos.Count > 0 ? request.Metadatos.ToDictionary(kvp => kvp.Key, kvp => kvp.Value) : null,
                NombreConexion = string.IsNullOrWhiteSpace(request.NombreConexion) ? null : request.NombreConexion
            };

            var resultado = await _crearBlob.EjecutarAsync(dto, context.CancellationToken);

            if (!resultado.EsExitoso)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, resultado.Error ?? ErrorDesconocido));
            }

            var blob = resultado.Valor!;
            return new BlobRespuesta
            {
                Exito = true,
                Mensaje = "Blob creado exitosamente",
                Blob = new BlobInfo
                {
                    Contenedor = blob.Contenedor,
                    NombreBlob = blob.NombreBlob,
                    Uri = blob.Uri,
                    TipoContenido = blob.TipoContenido,
                    Tamanio = blob.Tamanio,
                    FechaModificacion = blob.FechaModificacion.ToString("o"),
                    Metadatos = { blob.Metadatos }
                }
            };
        }
        catch (RpcException ex)
        {
            _logger.Error(
                "RpcException al crear blob (servicio gRPC Digitalización)",
                ex,
                DiccionarioRpcException(request.Contenedor, request.NombreBlob, ex));
            throw;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al crear blob gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { LogKeyContenedor, request.Contenedor },
                    { LogKeyNombreBlob, request.NombreBlob }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }

    public override async Task<EliminarBlobRespuesta> EliminarBlob(
        EliminarBlobSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var dto = new EliminarBlobDto
            {
                Contenedor = request.Contenedor,
                NombreBlob = request.NombreBlob,
                NombreConexion = string.IsNullOrWhiteSpace(request.NombreConexion) ? null : request.NombreConexion
            };

            var resultado = await _eliminarBlob.EjecutarAsync(dto, context.CancellationToken);

            if (!resultado.EsExitoso)
            {
                throw new RpcException(new Status(StatusCode.NotFound, resultado.Error ?? ErrorDesconocido));
            }

            return new EliminarBlobRespuesta
            {
                Exito = true,
                Mensaje = "Blob eliminado exitosamente"
            };
        }
        catch (RpcException)
        {
            throw;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al eliminar blob gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { LogKeyContenedor, request.Contenedor },
                    { LogKeyNombreBlob, request.NombreBlob }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }

    public override async Task<BlobRespuesta> ReemplazarBlob(
        ReemplazarBlobSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var dto = new ReemplazarBlobDto
            {
                Contenedor = request.Contenedor,
                NombreBlob = request.NombreBlob,
                Contenido = request.Contenido.ToByteArray(),
                TipoContenido = string.IsNullOrWhiteSpace(request.TipoContenido) ? null : request.TipoContenido,
                Metadatos = request.Metadatos.Count > 0 ? request.Metadatos.ToDictionary(kvp => kvp.Key, kvp => kvp.Value) : null,
                NombreConexion = string.IsNullOrWhiteSpace(request.NombreConexion) ? null : request.NombreConexion
            };

            var resultado = await _reemplazarBlob.EjecutarAsync(dto, context.CancellationToken);

            if (!resultado.EsExitoso)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, resultado.Error ?? ErrorDesconocido));
            }

            var blob = resultado.Valor!;
            return new BlobRespuesta
            {
                Exito = true,
                Mensaje = "Blob reemplazado exitosamente",
                Blob = new BlobInfo
                {
                    Contenedor = blob.Contenedor,
                    NombreBlob = blob.NombreBlob,
                    Uri = blob.Uri,
                    TipoContenido = blob.TipoContenido,
                    Tamanio = blob.Tamanio,
                    FechaModificacion = blob.FechaModificacion.ToString("o"),
                    Metadatos = { blob.Metadatos }
                }
            };
        }
        catch (RpcException ex)
        {
            _logger.Error(
                "RpcException al reemplazar blob (servicio gRPC Digitalización)",
                ex,
                DiccionarioRpcException(request.Contenedor, request.NombreBlob, ex));
            throw;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al reemplazar blob gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { LogKeyContenedor, request.Contenedor },
                    { LogKeyNombreBlob, request.NombreBlob }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }

    public override async Task<ObtenerBlobRespuesta> ObtenerBlob(
        ObtenerBlobSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var resultado = await _obtenerBlob.EjecutarAsync(
                request.Contenedor,
                request.NombreBlob,
                string.IsNullOrWhiteSpace(request.NombreConexion) ? null : request.NombreConexion,
                context.CancellationToken);

            if (!resultado.EsExitoso)
            {
                throw new RpcException(new Status(StatusCode.NotFound, resultado.Error ?? ErrorDesconocido));
            }

            var blob = resultado.Valor!;
            return new ObtenerBlobRespuesta
            {
                Exito = true,
                Mensaje = "Blob obtenido exitosamente",
                Contenido = ByteString.CopyFrom(blob.Contenido),
                Blob = new BlobInfo
                {
                    Contenedor = blob.Informacion.Contenedor,
                    NombreBlob = blob.Informacion.NombreBlob,
                    Uri = blob.Informacion.Uri,
                    TipoContenido = blob.Informacion.TipoContenido,
                    Tamanio = blob.Informacion.Tamanio,
                    FechaModificacion = blob.Informacion.FechaModificacion.ToString("o"),
                    Metadatos = { blob.Informacion.Metadatos }
                }
            };
        }
        catch (RpcException ex)
        {
            _logger.Error(
                "RpcException al obtener blob (servicio gRPC Digitalización)",
                ex,
                DiccionarioRpcException(request.Contenedor, request.NombreBlob, ex));
            throw;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al obtener blob gRPC",
                ex,
                new Dictionary<string, string>
                {
                    { LogKeyContenedor, request.Contenedor },
                    { LogKeyNombreBlob, request.NombreBlob }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }

    public override async Task<CrearEstructuraCarpetasDigitalizacionRespuesta> CrearEstructuraCarpetasDigitalizacion(
        CrearEstructuraCarpetasDigitalizacionSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var nombreConexion = string.IsNullOrWhiteSpace(request.NombreConexion) ? null : request.NombreConexion;
            var contenedor = string.IsNullOrWhiteSpace(request.Contenedor) ? null : request.Contenedor;

            var resultado = await _crearEstructuraCarpetasDigitalizacion.EjecutarAsync(
                request.NombreCarpetaRaiz,
                contenedor,
                nombreConexion,
                context.CancellationToken);

            if (!resultado.EsExitoso)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, resultado.Error ?? ErrorDesconocido));
            }

            var valor = resultado.Valor!;
            return new CrearEstructuraCarpetasDigitalizacionRespuesta
            {
                Exito = true,
                Mensaje = "Estructura creada o verificada exitosamente",
                NombreCarpetaRaizSanitizado = valor.NombreCarpetaRaizSanitizado,
                RutasMarcadoresCreadas = { valor.RutasMarcadoresCreadas },
                RutasMarcadoresExistentes = { valor.RutasMarcadoresExistentes }
            };
        }
        catch (Exception ex)
        {
            if (ex is RpcException)
            {
                throw;
            }

            _logger.Error(
                "Error gRPC al crear estructura de carpetas de digitalización",
                ex,
                new Dictionary<string, string>
                {
                    { LogKeyNombreCarpetaRaiz, request.NombreCarpetaRaiz }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }

    /// <inheritdoc />
    public override async Task<MoverBlobDigitalizacionRespuesta> MoverBlobDigitalizacion(
        MoverBlobDigitalizacionSolicitud request,
        ServerCallContext context)
    {
        try
        {
            var dto = new MoverBlobDigitalizacionDto
            {
                NombreCarpetaRaiz = request.NombreCarpetaRaiz,
                CarpetaOrigen = request.CarpetaOrigen,
                CarpetaDestino = request.CarpetaDestino,
                RutaRelativaBlob = request.RutaRelativaBlob,
                Contenedor = string.IsNullOrWhiteSpace(request.Contenedor) ? null : request.Contenedor,
                NombreConexion = string.IsNullOrWhiteSpace(request.NombreConexion) ? null : request.NombreConexion
            };

            var resultado = await _moverBlobDigitalizacion.EjecutarAsync(dto, context.CancellationToken);

            if (!resultado.EsExitoso)
            {
                throw CrearRpcExceptionPorFalloMover(resultado);
            }

            var valor = resultado.Valor!;
            return new MoverBlobDigitalizacionRespuesta
            {
                Exito = true,
                Mensaje = resultado.Mensaje,
                Contenedor = valor.Contenedor,
                NombreBlobOrigen = valor.NombreBlobOrigen,
                NombreBlobDestino = valor.NombreBlobDestino,
                UriDestino = valor.UriDestino
            };
        }
        catch (RpcException ex)
        {
            if (ex.StatusCode == StatusCode.Internal)
            {
                _logger.Error(
                    "RpcException interna al mover blob de digitalización (servicio gRPC)",
                    ex,
                    new Dictionary<string, string>
                    {
                        { LogKeyNombreCarpetaRaiz, request.NombreCarpetaRaiz },
                        { LogKeyGrpcStatusCode, ex.StatusCode.ToString() },
                        { LogKeyGrpcDetail, ex.Status.Detail ?? string.Empty }
                    });
            }

            throw;
        }
        catch (Exception ex)
        {
            _logger.Error(
                "Error al mover blob de digitalización (servicio gRPC)",
                ex,
                new Dictionary<string, string>
                {
                    { LogKeyNombreCarpetaRaiz, request.NombreCarpetaRaiz }
                });
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }

    private static RpcException CrearRpcExceptionPorFalloMover(ResultadoMoverBlobDigitalizacion resultado)
    {
        var codigo = resultado.CategoriaFallo switch
        {
            MoverBlobDigitalizacionFalloCategoria.Validacion => StatusCode.InvalidArgument,
            MoverBlobDigitalizacionFalloCategoria.OrigenNoExiste => StatusCode.NotFound,
            MoverBlobDigitalizacionFalloCategoria.DestinoExiste => StatusCode.AlreadyExists,
            MoverBlobDigitalizacionFalloCategoria.ErrorInterno => StatusCode.Internal,
            _ => StatusCode.Internal
        };

        return new RpcException(new Status(codigo, resultado.Mensaje));
    }

    private static Dictionary<string, string> DiccionarioRpcException(
        string contenedor,
        string nombreBlob,
        RpcException ex)
    {
        return new Dictionary<string, string>
        {
            { LogKeyContenedor, contenedor },
            { LogKeyNombreBlob, nombreBlob },
            { LogKeyGrpcStatusCode, ex.StatusCode.ToString() },
            { LogKeyGrpcDetail, ex.Status.Detail ?? string.Empty }
        };
    }
}
