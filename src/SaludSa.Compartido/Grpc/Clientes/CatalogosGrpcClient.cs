using Grpc.Core;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Catalogos;
using SaludSa.Compartido.Grpc.Contratos;
using System.Text.Json;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementacion del cliente gRPC para consumir el servicio de Catalogos
/// </summary>
public class CatalogosGrpcClient : ICatalogosGrpcClient
{
    private readonly CatalogosGrpc.CatalogosGrpcClient _cliente;
    private readonly ILogger<CatalogosGrpcClient> _logger;
    private readonly JsonSerializerOptions _jsonOptions;

    public CatalogosGrpcClient(
        CatalogosGrpc.CatalogosGrpcClient cliente,
        ILogger<CatalogosGrpcClient> logger)
    {
        _cliente = cliente;
        _logger = logger;
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    /// <inheritdoc />
    public async Task<PrecargaCatalogosRespuesta> PrecargarCatalogosAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Llamando a Catalogos.Service gRPC: PrecargarCatalogos");

        try
        {
            var respuesta = await _cliente.PrecargarCatalogosAsync(
                new PrecargarSolicitud(), 
                cancellationToken: cancellationToken);

            _logger.LogInformation("Precarga completada: {Cantidad} catalogos", respuesta.CatalogosActualizados);

            return new PrecargaCatalogosRespuesta(
                Exito: respuesta.Exito,
                Mensaje: respuesta.Mensaje,
                CatalogosActualizados: respuesta.CatalogosActualizados,
                Catalogos: respuesta.Catalogos.ToList(),
                FechaPrecarga: DateTime.TryParse(respuesta.FechaPrecarga, out var fecha) 
                    ? fecha 
                    : DateTime.UtcNow
            );
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "Error gRPC al precargar catalogos: {Status}", ex.StatusCode);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<CatalogoRespuestaDto> ObtenerCatalogoAsync(
        string tipoCatalogo, 
        long? id = null, 
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Llamando a Catalogos.Service gRPC: ObtenerCatalogo tipo={Tipo}, id={Id}", 
            tipoCatalogo, id);

        try
        {
            var solicitud = new ObtenerCatalogoSolicitud
            {
                TipoCatalogo = tipoCatalogo,
                Id = id ?? 0
            };

            var respuesta = await _cliente.ObtenerCatalogoAsync(solicitud, cancellationToken: cancellationToken);

            _logger.LogInformation("Catalogo obtenido: {Tipo}, registros: {Total}", 
                tipoCatalogo, respuesta.TotalRegistros);

            return new CatalogoRespuestaDto(
                Exito: respuesta.Exito,
                Mensaje: respuesta.Mensaje,
                DatosJson: respuesta.DatosJson,
                TotalRegistros: respuesta.TotalRegistros
            );
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound)
        {
            _logger.LogWarning("Catalogo no encontrado: {Tipo}. Ejecutar precarga primero.", tipoCatalogo);
            return new CatalogoRespuestaDto(
                Exito: false,
                Mensaje: $"Catalogo {tipoCatalogo} no encontrado. Ejecutar precarga primero.",
                DatosJson: "[]",
                TotalRegistros: 0
            );
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "Error gRPC al obtener catalogo {Tipo}: {Status}", tipoCatalogo, ex.StatusCode);
            throw;
        }
    }

    /// <inheritdoc />
    public async Task<CatalogoRespuestaDto<T>> ObtenerCatalogoAsync<T>(
        string tipoCatalogo, 
        long? id = null, 
        CancellationToken cancellationToken = default)
    {
        var respuesta = await ObtenerCatalogoAsync(tipoCatalogo, id, cancellationToken);

        T? datos = default;
        if (respuesta.Exito && !string.IsNullOrEmpty(respuesta.DatosJson))
        {
            try
            {
                datos = JsonSerializer.Deserialize<T>(respuesta.DatosJson, _jsonOptions);
            }
            catch (JsonException ex)
            {
                _logger.LogWarning(ex, "Error al deserializar catalogo {Tipo} a tipo {TipoDestino}", 
                    tipoCatalogo, typeof(T).Name);
            }
        }

        return new CatalogoRespuestaDto<T>(
            Exito: respuesta.Exito,
            Mensaje: respuesta.Mensaje,
            Datos: datos,
            TotalRegistros: respuesta.TotalRegistros
        );
    }

    /// <inheritdoc />
    public Task<CatalogoRespuestaDto<List<T>>> ObtenerProvinciasAsync<T>(CancellationToken cancellationToken = default)
        => ObtenerCatalogoAsync<List<T>>("provincias", null, cancellationToken);

    /// <inheritdoc />
    public Task<CatalogoRespuestaDto<List<T>>> ObtenerGenerosAsync<T>(CancellationToken cancellationToken = default)
        => ObtenerCatalogoAsync<List<T>>("generos", null, cancellationToken);

    /// <inheritdoc />
    public Task<CatalogoRespuestaDto<List<T>>> ObtenerTiposIdentificacionAsync<T>(CancellationToken cancellationToken = default)
        => ObtenerCatalogoAsync<List<T>>("tiposIdentificacion", null, cancellationToken);

    /// <inheritdoc />
    public Task<CatalogoRespuestaDto<List<T>>> ObtenerEmpresasAsync<T>(CancellationToken cancellationToken = default)
        => ObtenerCatalogoAsync<List<T>>("empresas", null, cancellationToken);

    /// <inheritdoc />
    public Task<CatalogoRespuestaDto<List<T>>> ObtenerTiposCuentaAsync<T>(CancellationToken cancellationToken = default)
        => ObtenerCatalogoAsync<List<T>>("tiposCuenta", null, cancellationToken);

    /// <inheritdoc />
    public Task<CatalogoRespuestaDto<List<T>>> ObtenerPeriodicidadesPagoAsync<T>(CancellationToken cancellationToken = default)
        => ObtenerCatalogoAsync<List<T>>("periodicidadesPago", null, cancellationToken);

    /// <inheritdoc />
    public Task<CatalogoRespuestaDto<List<T>>> ObtenerCiudadesAsync<T>(long provinciaId, CancellationToken cancellationToken = default)
        => ObtenerCatalogoAsync<List<T>>("ciudades", provinciaId, cancellationToken);

    /// <inheritdoc />
    public Task<CatalogoRespuestaDto<List<T>>> ObtenerPlanesAsync<T>(long sponsorId, CancellationToken cancellationToken = default)
        => ObtenerCatalogoAsync<List<T>>("planes", sponsorId, cancellationToken);

    /// <inheritdoc />
    public Task<CatalogoRespuestaDto<List<T>>> ObtenerZonificacionAsync<T>(long empresaId, CancellationToken cancellationToken = default)
        => ObtenerCatalogoAsync<List<T>>("zonificacion", empresaId, cancellationToken);
}


