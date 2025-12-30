using Grpc.Core;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SaludSa.Catalogos.Api.Grpc;
using SaludSa.Compartido.Grpc.Contratos;
using System.Text.Json;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementacion del cliente gRPC para consumir el servicio de Catalogos
/// Actúa como adaptador puro: traduce llamadas gRPC a DTOs sin lógica de negocio
/// </summary>
public class CatalogosGrpcClient : ICatalogosGrpcClient
{
    private readonly CatalogosGrpc.CatalogosGrpcClient _cliente;
    private readonly ILogger<CatalogosGrpcClient> _logger;
    private readonly JsonSerializerOptions _opcionesJson;

    public CatalogosGrpcClient(
        CatalogosGrpc.CatalogosGrpcClient cliente,
        ILogger<CatalogosGrpcClient> logger,
        IOptions<JsonSerializerOptions>? opcionesJson = null)
    {
        _cliente = cliente;
        _logger = logger;
        _opcionesJson = opcionesJson?.Value ?? new JsonSerializerOptions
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
                FechaPrecarga: DateTime.TryParse(respuesta.FechaPrecarga, out var fechaParseo) 
                    ? fechaParseo 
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
                datos = JsonSerializer.Deserialize<T>(respuesta.DatosJson, _opcionesJson);
            }
            catch (JsonException ex)
            {
                _logger.LogError(ex, "Error al deserializar catalogo {Tipo} a tipo {TipoDestino}", 
                    tipoCatalogo, typeof(T).Name);
                
                throw new InvalidOperationException(
                    $"Error al deserializar el catálogo '{tipoCatalogo}' al tipo '{typeof(T).Name}'. " +
                    $"Verifique que la estructura JSON coincida con el tipo esperado.", ex);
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

    /// <inheritdoc />
    public async Task<CatalogoRespuestaDto<T>> ObtenerCatalogoCompletoAsync<T>(
        string codigo,
        string? idEmpresa = null,
        CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Llamando a Catalogos.Service gRPC: ObtenerCatalogoCompleto codigo={Codigo}, idEmpresa={IdEmpresa}",
            codigo, idEmpresa ?? "null");

        try
        {
            var solicitud = new ObtenerCatalogoCompletoSolicitud
            {
                Codigo = codigo,
                IdEmpresa = idEmpresa ?? string.Empty
            };

            var respuesta = await _cliente.ObtenerCatalogoCompletoAsync(solicitud, cancellationToken: cancellationToken);

            _logger.LogInformation("Catálogo completo obtenido: {Codigo}, detalles: {Total}",
                codigo, respuesta.TotalDetalles);

            T? datos = default;
            if (respuesta.Exito && !string.IsNullOrEmpty(respuesta.DatosJson))
            {
                try
                {
                    datos = JsonSerializer.Deserialize<T>(respuesta.DatosJson, _opcionesJson);
                }
                catch (JsonException ex)
                {
                    _logger.LogError(ex, "Error al deserializar catálogo completo {Codigo} a tipo {TipoDestino}",
                        codigo, typeof(T).Name);

                    throw new InvalidOperationException(
                        $"Error al deserializar el catálogo completo '{codigo}' al tipo '{typeof(T).Name}'. " +
                        $"Verifique que la estructura JSON coincida con el tipo esperado.", ex);
                }
            }

            return new CatalogoRespuestaDto<T>(
                Exito: respuesta.Exito,
                Mensaje: respuesta.Mensaje,
                Datos: datos,
                TotalRegistros: respuesta.TotalDetalles
            );
        }
        catch (RpcException ex)
        {
            _logger.LogError(ex, "Error gRPC al obtener catálogo completo {Codigo}: {Status}", codigo, ex.StatusCode);
            throw;
        }
    }
}


