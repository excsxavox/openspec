using Grpc.Core;
using SaludSa.Catalogos.Nucleo.Catalogo.Aplicacion.CasosDeUso;
using System.Text.Json;

namespace SaludSa.Catalogos.Api.Grpc;

/// <summary>
/// Implementación del servicio gRPC de Catálogos
/// </summary>
public class CatalogosServicioGrpc : CatalogosGrpc.CatalogosGrpcBase
{
    private readonly PrecargarCatalogosCasoDeUso _precargarCatalogos;
    private readonly ObtenerCatalogoCasoDeUso _obtenerCatalogo;
    private readonly ILogger<CatalogosServicioGrpc> _logger;

    public CatalogosServicioGrpc(
        PrecargarCatalogosCasoDeUso precargarCatalogos,
        ObtenerCatalogoCasoDeUso obtenerCatalogo,
        ILogger<CatalogosServicioGrpc> logger)
    {
        _precargarCatalogos = precargarCatalogos;
        _obtenerCatalogo = obtenerCatalogo;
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
            var resultado = await _precargarCatalogos.EjecutarAsync(context.CancellationToken);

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
            // Validar tipo de catálogo
            var catalogosValidos = new[] 
            { 
                "provincias", "generos", "tiposIdentificacion", "empresas",
                "estructurasPyme", "partesPyme", "materialesPyme", "aceptacionesPyme",
                "tiposCuenta", "periodicidadesPago", "ciudades", "planes", "zonificacion"
            };

            if (!catalogosValidos.Contains(request.TipoCatalogo))
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, 
                    $"Tipo de catálogo no válido. Válidos: {string.Join(", ", catalogosValidos)}"));
            }

            // Validar que catálogos específicos tengan ID
            var requierenId = new[] { "ciudades", "planes", "zonificacion" };
            if (requierenId.Contains(request.TipoCatalogo) && request.Id <= 0)
            {
                throw new RpcException(new Status(StatusCode.InvalidArgument, 
                    $"El catálogo '{request.TipoCatalogo}' requiere un ID"));
            }

            // Construir clave de caché
            var clave = request.Id > 0 
                ? $"{request.TipoCatalogo}:{request.Id}" 
                : request.TipoCatalogo;

            var datos = await _obtenerCatalogo.EjecutarAsync<object>(clave, context.CancellationToken);

            if (datos == null)
            {
                throw new RpcException(new Status(StatusCode.NotFound, 
                    $"Catálogo '{request.TipoCatalogo}' no encontrado en caché. Ejecuta PrecargarCatalogos primero."));
            }

            // Serializar a JSON
            var datosJson = JsonSerializer.Serialize(datos, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
                WriteIndented = false
            });

            // Contar registros si es una lista
            var totalRegistros = datos is System.Collections.ICollection collection 
                ? collection.Count 
                : 1;

            _logger.LogInformation("Catálogo gRPC obtenido: {Tipo}, registros: {Total}", 
                request.TipoCatalogo, totalRegistros);

            return new CatalogoRespuesta
            {
                Exito = true,
                Mensaje = $"{request.TipoCatalogo} obtenido exitosamente",
                DatosJson = datosJson,
                TotalRegistros = totalRegistros
            };
        }
        catch (RpcException)
        {
            throw; // Re-lanzar excepciones gRPC
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al obtener catálogo gRPC");
            throw new RpcException(new Status(StatusCode.Internal, $"Error: {ex.Message}"));
        }
    }
}


