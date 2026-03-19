using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Compartido.Grpc.Clientes;

/// <summary>
/// Interface del cliente gRPC para consumir el servicio de Catalogos
/// </summary>
public interface ICatalogosGrpcClient
{
    /// <summary>
    /// Ejecuta la precarga de todos los catalogos en Redis
    /// </summary>
    Task<PrecargaCatalogosRespuesta> PrecargarCatalogosAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un catalogo generico por tipo (retorna JSON)
    /// </summary>
    Task<CatalogoRespuestaDto> ObtenerCatalogoAsync(string tipoCatalogo, long? id = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un catalogo tipado deserializado
    /// </summary>
    Task<CatalogoRespuestaDto<T>> ObtenerCatalogoAsync<T>(string tipoCatalogo, long? id = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene las provincias
    /// </summary>
    Task<CatalogoRespuestaDto<List<T>>> ObtenerProvinciasAsync<T>(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los géneros. Envía Id por defecto 1 al catálogo gRPC cuando no hay sponsor explícito.
    /// </summary>
    Task<CatalogoRespuestaDto<List<T>>> ObtenerGenerosAsync<T>(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los tipos de identificacion
    /// </summary>
    Task<CatalogoRespuestaDto<List<T>>> ObtenerTiposIdentificacionAsync<T>(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene las empresas
    /// </summary>
    Task<CatalogoRespuestaDto<List<T>>> ObtenerEmpresasAsync<T>(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los tipos de cuenta
    /// </summary>
    Task<CatalogoRespuestaDto<List<T>>> ObtenerTiposCuentaAsync<T>(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene las periodicidades de pago
    /// </summary>
    Task<CatalogoRespuestaDto<List<T>>> ObtenerPeriodicidadesPagoAsync<T>(CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene las ciudades por provincia
    /// </summary>
    Task<CatalogoRespuestaDto<List<T>>> ObtenerCiudadesAsync<T>(long provinciaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene los planes por sponsor
    /// </summary>
    Task<CatalogoRespuestaDto<List<T>>> ObtenerPlanesAsync<T>(long sponsorId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene la zonificacion por empresa
    /// </summary>
    Task<CatalogoRespuestaDto<List<T>>> ObtenerZonificacionAsync<T>(long empresaId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un catálogo maestro con detalles por código (ej: TIPOS_IDENTIFICACION)
    /// </summary>
    Task<CatalogoRespuestaDto> ObtenerCatalogoPorCodigoAsync(string codigoCatalogo, Guid? idEmpresa = null, CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene planes con precios organizados jerárquicamente
    /// </summary>
    Task<CatalogoRespuestaDto> ObtenerPlanesConPreciosAsync(
        long idSponsor,
        List<long>? idGruposProducto = null,
        string? periodicidad = null,
        int? tipoIdentificacion = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra una persona/venta en Affinity
    /// </summary>
    Task<CatalogoRespuestaDto> RegistrarPersonaAsync(
        string datosJson,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Registra una propiedad/venta en Affinity
    /// </summary>
    Task<CatalogoRespuestaDto> RegistrarPropiedadAsync(
        string datosJson,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene las plantillas HTML de certificado desde Affinity
    /// </summary>
    Task<CatalogoRespuestaDto> ObtenerPlantillasCertificadoAsync(
        long clientTypeId,
        long planId,
        long paymentTypeId,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Obtiene un detalle de catálogo por IdCatalogoDetalles. DatosJson contiene el JSON del detalle (Valor, IdCatalogoDetallePadre, etc.) o vacío si no existe.
    /// </summary>
    Task<CatalogoRespuestaDto> ObtenerCatalogoDetallePorIdAsync(Guid idCatalogoDetalles, CancellationToken cancellationToken = default);
}







