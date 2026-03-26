using Grpc.Core;
using Microsoft.Extensions.Options;
using SaludSa.Compartido.Grpc.Catalogos;
using SaludSa.Compartido.Grpc.Contratos;
using SaludSa.Compartido.Logging.Abstractions;
using System.Globalization;
using System.Text.Json;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Implementacion del cliente gRPC para consumir el servicio de Catalogos
/// Actúa como adaptador puro: traduce llamadas gRPC a DTOs sin lógica de negocio
/// </summary>
public class CatalogosGrpcClient : ICatalogosGrpcClient
{
    private const string CLAVE_STATUS = "Status";
    /// <summary>
    /// Id enviado a gRPC para el catálogo de géneros cuando no hay sponsor explícito.
    /// </summary>
    private const long IdCatalogoGenerosPorDefecto = 1L;
    
    private readonly CatalogosGrpc.CatalogosGrpcClient _cliente;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly JsonSerializerOptions _opcionesJson;

    public CatalogosGrpcClient(
        CatalogosGrpc.CatalogosGrpcClient cliente,
        ILoggerPort loggerEventGrid,
        IOptions<JsonSerializerOptions>? opcionesJson = null)
    {
        _cliente = cliente;
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _opcionesJson = opcionesJson?.Value ?? new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        };
    }

    /// <inheritdoc />
    public async Task<PrecargaCatalogosRespuesta> PrecargarCatalogosAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            var respuesta = await _cliente.PrecargarCatalogosAsync(
                new PrecargarSolicitud(), 
                cancellationToken: cancellationToken);

            return new PrecargaCatalogosRespuesta(
                Exito: respuesta.Exito,
                Mensaje: respuesta.Mensaje,
                CatalogosActualizados: respuesta.CatalogosActualizados,
                Catalogos: respuesta.Catalogos.ToList(),
                FechaPrecarga: DateTime.TryParse(respuesta.FechaPrecarga, CultureInfo.InvariantCulture, DateTimeStyles.None, out var fechaParseo) 
                    ? fechaParseo 
                    : DateTime.UtcNow
            );
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al precargar catalogos",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_STATUS, ex.StatusCode.ToString() }
                });
            throw new RpcException(ex.Status, ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<CatalogoRespuestaDto> ObtenerCatalogoAsync(
        string tipoCatalogo, 
        long? id = null, 
        CancellationToken cancellationToken = default)
    {
        var solicitud = new ObtenerCatalogoSolicitud
        {
            TipoCatalogo = tipoCatalogo,
            Id = id ?? 0
        };

        var respuesta = await _cliente.ObtenerCatalogoAsync(solicitud, cancellationToken: cancellationToken);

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
                _loggerEventGrid.Error(
                    "Error al deserializar catalogo",
                    ex,
                    new Dictionary<string, string>
                    {
                        { "Tipo", tipoCatalogo },
                        { "TipoDestino", typeof(T).Name }
                    });
                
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
        => ObtenerCatalogoAsync<List<T>>("generos", IdCatalogoGenerosPorDefecto, cancellationToken);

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
    public async Task<CatalogoRespuestaDto> ObtenerCatalogoPorCodigoAsync(
        string codigoCatalogo, 
        Guid? idEmpresa = null, 
        CancellationToken cancellationToken = default)
    {
        var solicitud = new ObtenerCatalogoPorCodigoSolicitud
        {
            CodigoCatalogo = codigoCatalogo,
            IdEmpresa = idEmpresa?.ToString() ?? string.Empty
        };

        var respuesta = await _cliente.ObtenerCatalogoPorCodigoAsync(solicitud, cancellationToken: cancellationToken);

        return new CatalogoRespuestaDto(
            Exito: respuesta.Exito,
            Mensaje: respuesta.Mensaje,
            DatosJson: respuesta.DatosJson,
            TotalRegistros: respuesta.TotalRegistros
        );
    }

    /// <inheritdoc />
    public async Task<CatalogoRespuestaDto> ObtenerPlanesConPreciosAsync(
        long idSponsor,
        List<long>? idGruposProducto = null,
        string? periodicidad = null,
        int? tipoIdentificacion = null,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ObtenerPlanesConPreciosSolicitud
            {
                IdSponsor = idSponsor,
                Periodicidad = periodicidad ?? string.Empty,
                TipoIdentificacion = tipoIdentificacion ?? 0
            };

            if (idGruposProducto != null && idGruposProducto.Count > 0)
            {
                solicitud.IdGruposProducto.AddRange(idGruposProducto);
            }

            var respuesta = await _cliente.ObtenerPlanesConPreciosAsync(solicitud, cancellationToken: cancellationToken);

            return new CatalogoRespuestaDto(
                Exito: respuesta.Exito,
                Mensaje: respuesta.Mensaje,
                DatosJson: respuesta.DatosJson,
                TotalRegistros: respuesta.TotalRegistros
            );
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener planes con precios",
                ex,
                new Dictionary<string, string>
                {
                    { "IdSponsor", idSponsor.ToString() },
                    { "Status", ex.StatusCode.ToString() }
                });
            throw new RpcException(ex.Status, ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<CatalogoRespuestaDto> RegistrarPersonaAsync(
        string datosJson,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new RegistrarPersonaSolicitud
            {
                DatosJson = datosJson
            };

            var respuesta = await _cliente.RegistrarPersonaAsync(solicitud, cancellationToken: cancellationToken);

            return new CatalogoRespuestaDto(
                Exito: respuesta.Exito,
                Mensaje: respuesta.Mensaje,
                DatosJson: respuesta.DatosJson,
                TotalRegistros: respuesta.TotalRegistros
            );
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al registrar persona",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_STATUS, ex.StatusCode.ToString() }
                });
            throw new RpcException(ex.Status, ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<CatalogoRespuestaDto> RegistrarPropiedadAsync(
        string datosJson,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new RegistrarPropiedadSolicitud
            {
                DatosJson = datosJson
            };
            
            var respuesta = await _cliente.RegistrarPropiedadAsync(solicitud, cancellationToken: cancellationToken);

            return new CatalogoRespuestaDto(
                Exito: respuesta.Exito,
                Mensaje: respuesta.Mensaje,
                DatosJson: respuesta.DatosJson,
                TotalRegistros: respuesta.TotalRegistros
            );
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al registrar propiedad",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_STATUS, ex.StatusCode.ToString() },
                    { "StatusDetail", ex.Status.Detail ?? "N/A" },
                    { "StatusCode", ex.Status.StatusCode.ToString() }
                });
            throw new RpcException(ex.Status, ex.Message);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al registrar propiedad",
                ex,
                new Dictionary<string, string>
                {
                    { "Tipo", ex.GetType().Name }
                });
            throw new InvalidOperationException($"Error al registrar propiedad: {ex.Message}", ex);
        }
    }

    /// <inheritdoc />
    public async Task<CatalogoRespuestaDto> ObtenerPlantillasCertificadoAsync(
        long clientTypeId,
        long planId,
        long paymentTypeId,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var solicitud = new ObtenerPlantillasCertificadoSolicitud
            {
                ClientTypeId = clientTypeId,
                PlanId = planId,
                PaymentTypeId = paymentTypeId
            };

            var respuesta = await _cliente.ObtenerPlantillasCertificadoAsync(solicitud, cancellationToken: cancellationToken);

            return new CatalogoRespuestaDto(
                Exito: respuesta.Exito,
                Mensaje: respuesta.Mensaje,
                DatosJson: respuesta.DatosJson,
                TotalRegistros: respuesta.TotalRegistros
            );
        }
        catch (RpcException ex)
        {
            _loggerEventGrid.Error(
                "Error gRPC al obtener plantillas de certificado",
                ex,
                new Dictionary<string, string>
                {
                    { CLAVE_STATUS, ex.StatusCode.ToString() },
                    { "ClientTypeId", clientTypeId.ToString() },
                    { "PlanId", planId.ToString() },
                    { "PaymentTypeId", paymentTypeId.ToString() }
                });
            throw new RpcException(ex.Status, ex.Message);
        }
    }

    /// <inheritdoc />
    public async Task<CatalogoRespuestaDto> ObtenerCatalogoDetallePorIdAsync(Guid idCatalogoDetalles, CancellationToken cancellationToken = default)
    {
        var solicitud = new ObtenerCatalogoDetallePorIdSolicitud
        {
            IdCatalogoDetalles = idCatalogoDetalles.ToString()
        };
        var respuesta = await _cliente.ObtenerCatalogoDetallePorIdAsync(solicitud, cancellationToken: cancellationToken);
        return new CatalogoRespuestaDto(
            Exito: respuesta.Exito,
            Mensaje: respuesta.Mensaje,
            DatosJson: respuesta.DatosJson,
            TotalRegistros: string.IsNullOrEmpty(respuesta.DatosJson) ? 0 : 1);
    }
}


