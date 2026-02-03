using System.Text.Json;
using SaludSa.Compartido.Dominio.Resultados;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles;
using SaludSa.Ventas.Core.Certificado.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos;
using EntidadesCliente = SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;

/// <summary>
/// Caso de uso para obtener una venta completa por ID con todas sus relaciones
/// Incluye documentos, inmuebles, titular y métodos de pago
/// </summary>
public class ObtenerVentaCompletaPorIdCasoDeUso
{
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly ConsultarDocumentosCasoDeUso _consultarDocumentosCasoDeUso;
    private readonly RepositoriosCliente _repositoriosCliente;
    private readonly VentaCompletaCargaHelper _cargaHelper;
    private readonly ILoggerPort _loggerEventGrid;

    private const string ClaveIdVentas = "IdVentas";

    /// <summary>
    /// Inicializa una nueva instancia de la clase ObtenerVentaCompletaPorIdCasoDeUso
    /// </summary>
    /// <param name="ventaRepositorio">Repositorio para acceder a las ventas</param>
    /// <param name="consultarDocumentosCasoDeUso">Caso de uso para consultar documentos</param>
    /// <param name="repositoriosCliente">Repositorios agrupados relacionados con clientes</param>
    /// <param name="loggerEventGrid">Logger para registrar eventos y errores</param>
    /// <exception cref="ArgumentNullException">Se lanza cuando alguno de los parámetros es null</exception>
    public ObtenerVentaCompletaPorIdCasoDeUso(
        IVentaRepositorio ventaRepositorio,
        ConsultarDocumentosCasoDeUso consultarDocumentosCasoDeUso,
        RepositoriosCliente repositoriosCliente,
        ILoggerPort loggerEventGrid)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _consultarDocumentosCasoDeUso = consultarDocumentosCasoDeUso ?? throw new ArgumentNullException(nameof(consultarDocumentosCasoDeUso));
        _repositoriosCliente = repositoriosCliente ?? throw new ArgumentNullException(nameof(repositoriosCliente));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _cargaHelper = new VentaCompletaCargaHelper(repositoriosCliente);
    }

    /// <summary>
    /// Ejecuta la obtención de una venta completa por ID con todas sus relaciones
    /// Carga documentos, inmuebles, titular, contratante, facturación, métodos de pago y contactos
    /// </summary>
    /// <param name="idVentas">Identificador único de la venta a obtener</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Resultado que contiene la venta completa con todas sus relaciones o un mensaje de error</returns>
    public async Task<Resultado<VentaCompletaDto>> EjecutarAsync(
        Guid idVentas,
        CancellationToken cancellationToken = default)
    {
        try
        {
            // Obtener la venta por ID
            var venta = await _ventaRepositorio.ObtenerPorIdAsync(idVentas, cancellationToken);

            if (venta == null)
            {
                return Resultado<VentaCompletaDto>.Fallo(
                    $"No se encontró la venta con ID {idVentas}");
            }

            // Mapear la entidad a DTO
            var ventaDto = VentaMapperHelper.MapearADto(venta);

            // Cargar todas las relaciones
            var documentos = await CargarDocumentosAsync(idVentas, cancellationToken);
            var inmuebles = await _cargaHelper.CargarInmueblesAsync(idVentas, cancellationToken);
            var titular = await _cargaHelper.CargarTitularAsync(ventaDto.IdClienteTipoTitular, cancellationToken);
            var contratante = await _cargaHelper.CargarContratanteAsync(ventaDto.IdClienteTipoContratante, cancellationToken);
            var facturacion = await _cargaHelper.CargarFacturacionAsync(ventaDto.IdIntervinienteTipoFacturacion, cancellationToken);
            // IdMetodosPago se guarda como GUID string (no JSON)
            // Mantiene compatibilidad con formato antiguo (JSON array) si existe
            var idMetodosPagoString = venta.IdMetodosPago;
            var metodosPago = await CargarMetodosPagoAsync(idMetodosPagoString, ventaDto.IdClienteTipoContratante, ventaDto.IdVentas, cancellationToken);
            var contactos = await _cargaHelper.CargarContactosAsync(ventaDto.IdClienteTipoContratante, cancellationToken);

            // Construir la venta completa
            var ventaCompleta = new VentaCompletaDto(
                Venta: ventaDto,
                Titular: titular,
                Contratante: contratante,
                Facturacion: facturacion,
                MetodosPago: metodosPago,
                Documentos: documentos,
                Inmuebles: inmuebles,
                Contactos: contactos);

            return Resultado<VentaCompletaDto>.Exito(ventaCompleta);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener venta completa por ID",
                ex,
                new Dictionary<string, string>
                {
                    { ClaveIdVentas, idVentas.ToString() },
                    { "Mensaje", ex.Message }
                });
            return Resultado<VentaCompletaDto>.Fallo(
                $"Error al obtener venta completa: {ex.Message}");
        }
    }


    /// <summary>
    /// Carga los documentos asociados a una venta
    /// </summary>
    /// <param name="idVentas">Identificador único de la venta</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Lista de documentos de la venta. Retorna lista vacía si ocurre un error</returns>
    private async Task<List<DocumentoDto>> CargarDocumentosAsync(
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        return await EjecutarConManejoErrorAsync(
            async () =>
            {
                var documentosRequest = new ConsultarDocumentosRequest(
                    IdVentas: idVentas,
                    IdCatTipoDocumento: null,
                    IdCatEstadoDocumento: null,
                    NumeroCertificado: null,
                    IdGeneradoPorUsuario: null,
                    FechaGeneracionDesde: null,
                    FechaGeneracionHasta: null);

                var respuestaDocumentos = await _consultarDocumentosCasoDeUso.EjecutarAsync(
                    documentosRequest,
                    pagina: null,
                    tamanoPagina: null,
                    cancellationToken);

                return respuestaDocumentos.Datos ?? new List<DocumentoDto>();
            },
            "cargar documentos de la venta",
            new Dictionary<string, string> { { ClaveIdVentas, idVentas.ToString() } },
            defaultValue: new List<DocumentoDto>());
    }


    /// <summary>
    /// Ejecuta una operación asíncrona con manejo de errores consistente
    /// Registra errores en el logger y retorna un valor por defecto en caso de excepción
    /// </summary>
    /// <typeparam name="T">Tipo de dato que retorna la operación</typeparam>
    /// <param name="operacion">Función asíncrona a ejecutar</param>
    /// <param name="descripcionOperacion">Descripción de la operación para el log de errores</param>
    /// <param name="datosLog">Diccionario con datos adicionales para el log</param>
    /// <param name="defaultValue">Valor por defecto a retornar si ocurre una excepción</param>
    /// <returns>Resultado de la operación o el valor por defecto si ocurre un error</returns>
    private async Task<T> EjecutarConManejoErrorAsync<T>(
        Func<Task<T>> operacion,
        string descripcionOperacion,
        Dictionary<string, string> datosLog,
        T defaultValue)
    {
        try
        {
            return await operacion();
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"Error al {descripcionOperacion}",
                ex,
                datosLog);
            return defaultValue;
        }
    }

    /// <summary>
    /// Carga el método de pago de la venta desde la tabla de Clientes
    /// IdMetodosPago se guarda como GUID string (no JSON)
    /// </summary>
    /// <param name="idMetodosPagoString">GUID string del método de pago</param>
    /// <param name="idCliente">Identificador del cliente asociado a la venta</param>
    /// <param name="idVentas">Identificador único de la venta</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Lista con el método de pago activo asociado a la venta. Retorna lista vacía si no hay método o ocurre un error</returns>
    private async Task<List<MetodoPagoDto>> CargarMetodosPagoAsync(
        string? idMetodosPagoString,
        Guid idCliente,
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        return await EjecutarConManejoErrorAsync(
            async () =>
            {
                if (string.IsNullOrWhiteSpace(idMetodosPagoString))
                {
                    return new List<MetodoPagoDto>();
                }

                // Intentar parsear como GUID directo (nuevo formato)
                if (Guid.TryParse(idMetodosPagoString, out var idMetodoPago))
                {
                    var metodoPagoDto = await ObtenerMetodoPagoDtoAsync(idMetodoPago, idVentas, cancellationToken);
                    if (metodoPagoDto != null)
                    {
                        return new List<MetodoPagoDto> { metodoPagoDto };
                    }
                }

                // Compatibilidad con formato antiguo (JSON array) - intentar deserializar
                var idsMetodosPago = DeserializarIdsMetodosPago(idMetodosPagoString, idCliente);
                if (idsMetodosPago != null && idsMetodosPago.Count > 0)
                {
                    return await ProcesarMetodosPagoAsync(idsMetodosPago, idVentas, cancellationToken);
                }

                return new List<MetodoPagoDto>();
            },
            "cargar métodos de pago de la venta",
            new Dictionary<string, string> 
            { 
                { "IdCliente", idCliente.ToString() },
                { ClaveIdVentas, idVentas.ToString() },
                { "IdMetodosPago", idMetodosPagoString ?? "null" }
            },
            defaultValue: new List<MetodoPagoDto>());
    }

    /// <summary>
    /// Verifica si el string de método de pago está vacío o es inválido
    /// Mantiene compatibilidad con formato antiguo (JSON array)
    /// </summary>
    /// <param name="idMetodosPagoString">GUID string o JSON con la lista de IDs de métodos de pago a validar</param>
    /// <returns>True si está vacío, es null, contiene solo espacios en blanco o es un array vacío "[]"</returns>
    private static bool EsJsonMetodosPagoVacio(string? idMetodosPagoString)
    {
        return string.IsNullOrWhiteSpace(idMetodosPagoString) || idMetodosPagoString == "[]";
    }

    /// <summary>
    /// Deserializa los IDs de métodos de pago desde GUID string o JSON array
    /// Primero intenta parsear como GUID directo (nuevo formato), luego como JSON array (formato antiguo)
    /// Maneja errores de deserialización registrándolos en el logger
    /// </summary>
    /// <param name="idMetodosPagoString">GUID string o JSON con la lista de IDs de métodos de pago a deserializar</param>
    /// <param name="idCliente">Identificador del cliente para el log de errores</param>
    /// <returns>Lista de GUIDs de métodos de pago o null si ocurre un error en la deserialización</returns>
    private List<Guid>? DeserializarIdsMetodosPago(string? idMetodosPagoString, Guid idCliente)
    {
        if (string.IsNullOrWhiteSpace(idMetodosPagoString))
        {
            return null;
        }

        // Intentar parsear como GUID directo (nuevo formato)
        if (Guid.TryParse(idMetodosPagoString, out var guid))
        {
            return new List<Guid> { guid };
        }

        // Compatibilidad con formato antiguo (JSON array)
        try
        {
            return JsonSerializer.Deserialize<List<Guid>>(idMetodosPagoString);
        }
        catch (JsonException ex)
        {
            _loggerEventGrid.Error(
                "Error al deserializar métodos de pago",
                ex,
                new Dictionary<string, string>
                {
                    { "IdCliente", idCliente.ToString() },
                    { "IdMetodosPago", idMetodosPagoString ?? "null" }
                });
            return null;
        }
    }

    /// <summary>
    /// Procesa y carga los métodos de pago desde la tabla de Clientes
    /// Itera sobre los IDs y carga cada método de pago activo desde el repositorio
    /// </summary>
    /// <param name="idsMetodosPago">Lista de identificadores únicos de métodos de pago a cargar</param>
    /// <param name="idVentas">Identificador único de la venta para asociar los métodos de pago</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>Lista de métodos de pago activos convertidos a DTOs. Retorna lista vacía si el repositorio no está disponible</returns>
    private async Task<List<MetodoPagoDto>> ProcesarMetodosPagoAsync(
        List<Guid> idsMetodosPago,
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        var metodosPago = new List<MetodoPagoDto>();

        if (_repositoriosCliente.MetodoPagoClienteRepositorio == null)
        {
            return metodosPago;
        }

        foreach (var idMetodoPago in idsMetodosPago)
        {
            var metodoPagoDto = await ObtenerMetodoPagoDtoAsync(idMetodoPago, idVentas, cancellationToken);
            if (metodoPagoDto != null)
            {
                metodosPago.Add(metodoPagoDto);
            }
        }

        return metodosPago;
    }

    /// <summary>
    /// Obtiene un método de pago DTO desde el repositorio si está activo
    /// Valida que el método de pago exista y esté activo antes de convertirlo a DTO
    /// </summary>
    /// <param name="idMetodoPago">Identificador único del método de pago a obtener</param>
    /// <param name="idVentas">Identificador único de la venta para asociar el método de pago</param>
    /// <param name="cancellationToken">Token de cancelación para la operación asíncrona</param>
    /// <returns>DTO del método de pago si existe y está activo, null en caso contrario</returns>
    private async Task<MetodoPagoDto?> ObtenerMetodoPagoDtoAsync(
        Guid idMetodoPago,
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        if (_repositoriosCliente.MetodoPagoClienteRepositorio == null)
        {
            return null;
        }

        var metodoPagoCliente = await _repositoriosCliente.MetodoPagoClienteRepositorio
            .ObtenerPorIdAsync(idMetodoPago, cancellationToken);

        if (metodoPagoCliente == null || !metodoPagoCliente.Activo)
        {
            return null;
        }

        return ConvertirMetodoPagoClienteADto(metodoPagoCliente, idVentas);
    }


    /// <summary>
    /// Convierte un método de pago del cliente a DTO
    /// Mapea las propiedades básicas de la entidad al DTO y asocia el ID de la venta
    /// </summary>
    /// <param name="metodoPagoCliente">Entidad de método de pago del cliente a convertir</param>
    /// <param name="idVentas">Identificador único de la venta para asociar el método de pago</param>
    /// <returns>DTO del método de pago con las propiedades mapeadas. Nota: La información específica (TarjetaCredito, TransferenciaBancaria) está en JSON y requiere procesamiento adicional en el cliente</returns>
    private static MetodoPagoDto ConvertirMetodoPagoClienteADto(EntidadesCliente.MetodoPagoCliente metodoPagoCliente, Guid idVentas)
    {
        return new MetodoPagoDto
        {
            IdMetodosPago = metodoPagoCliente.IdMetodosPago,
            IdVentas = idVentas, // Asignar el ID de la venta para que el frontend pueda identificar a qué venta pertenece
            IdCatTipoMetodoPago = metodoPagoCliente.IdCatTipoMetodoPago,
            InformacionMetodoPago = metodoPagoCliente.InformacionMetodoPago,
            Observaciones = metodoPagoCliente.Observaciones,
            Activo = metodoPagoCliente.Activo,
            FechaCreacion = metodoPagoCliente.FechaCreacion,
            TarjetaCredito = null, // Se deserializa en el cliente desde InformacionMetodoPago
            TransferenciaBancaria = null // Se deserializa en el cliente desde InformacionMetodoPago
        };
    }


}
