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
    /// </summary>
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
            // Usar directamente el valor JSON de la entidad en lugar de serializar de nuevo
            // venta.IdMetodosPago ya es un string JSON desde la base de datos
            var idMetodosPagoJson = venta.IdMetodosPago;
            var metodosPago = await CargarMetodosPagoAsync(idMetodosPagoJson, ventaDto.IdClienteTipoContratante, ventaDto.IdVentas, cancellationToken);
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
    /// Carga los documentos de una venta
    /// </summary>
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
    /// </summary>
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
    /// Carga los métodos de pago de la venta desde la tabla de Clientes
    /// </summary>
    private async Task<List<MetodoPagoDto>> CargarMetodosPagoAsync(
        string? idMetodosPagoJson,
        Guid idCliente,
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        return await EjecutarConManejoErrorAsync(
            async () =>
            {
                var metodosPago = new List<MetodoPagoDto>();

                // Si no hay métodos de pago guardados, retornar lista vacía
                if (string.IsNullOrWhiteSpace(idMetodosPagoJson) || idMetodosPagoJson == "[]")
                {
                    return metodosPago;
                }

                try
                {
                    // Parsear el JSON con los IDs de métodos de pago
                    var idsMetodosPago = JsonSerializer.Deserialize<List<Guid>>(idMetodosPagoJson);

                    if (idsMetodosPago == null || idsMetodosPago.Count == 0)
                    {
                        return metodosPago;
                    }

                    // Cargar cada método de pago desde la tabla de Clientes
                    foreach (var idMetodoPago in idsMetodosPago)
                    {
                        if (_repositoriosCliente.MetodoPagoClienteRepositorio == null)
                        {
                            continue;
                        }

                        var metodoPagoCliente = await _repositoriosCliente.MetodoPagoClienteRepositorio
                            .ObtenerPorIdAsync(idMetodoPago, cancellationToken);

                        if (metodoPagoCliente != null && metodoPagoCliente.Activo)
                        {
                            // Convertir el método de pago del cliente al DTO
                            var metodoPagoDto = ConvertirMetodoPagoClienteADto(metodoPagoCliente, idVentas);
                            metodosPago.Add(metodoPagoDto);
                        }
                    }
                }
                catch (JsonException ex)
                {
                    _loggerEventGrid.Error(
                        "Error al deserializar métodos de pago",
                        ex,
                        new Dictionary<string, string>
                        {
                            { "IdCliente", idCliente.ToString() },
                            { "IdMetodosPagoJson", idMetodosPagoJson }
                        });
                }

                return metodosPago;
            },
            "cargar métodos de pago de la venta",
            new Dictionary<string, string> 
            { 
                { "IdCliente", idCliente.ToString() },
                { ClaveIdVentas, idVentas.ToString() },
                { "IdMetodosPagoJson", idMetodosPagoJson ?? "null" }
            },
            defaultValue: new List<MetodoPagoDto>());
    }


    /// <summary>
    /// Convierte un método de pago del cliente a DTO
    /// Nota: La información específica está en JSON y requiere procesamiento adicional
    /// </summary>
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
