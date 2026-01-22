using System.Text.Json;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para enriquecer un GenerarCertificadoRequest desde los datos de una venta existente
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaServicio : IEnriquecerCertificadoRequestDesdeVentaServicio
{
    private const string IdCatTipoDocumentoCertificado = "CERTIFICADO";
    
    private readonly IVentaRepositorio _ventaRepositorio;
    private readonly IClienteRepositorio _clienteRepositorio;
    private readonly IIntervinienteRepositorio _intervinienteRepositorio;
    private readonly IDocumentoRepositorio _documentoRepositorio;
    private readonly IMetodoPagoClienteRepositorio _metodoPagoClienteRepositorio;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly ILoggerPort _logger;

    public EnriquecerCertificadoRequestDesdeVentaServicio(
        IVentaRepositorio ventaRepositorio,
        IClienteRepositorio clienteRepositorio,
        IIntervinienteRepositorio intervinienteRepositorio,
        IDocumentoRepositorio documentoRepositorio,
        IMetodoPagoClienteRepositorio metodoPagoClienteRepositorio,
        IServicioCatalogos servicioCatalogos,
        ILoggerPort logger)
    {
        _ventaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
        _clienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
        _intervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
        _documentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
        _metodoPagoClienteRepositorio = metodoPagoClienteRepositorio ?? throw new ArgumentNullException(nameof(metodoPagoClienteRepositorio));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<GenerarCertificadoRequest> EnriquecerDesdeVentaAsync(
        GenerarCertificadoDesdeVentaRequest request,
        int? idEmpresaDelToken,
        CancellationToken cancellationToken = default)
    {
        // 1. Obtener la venta
        var venta = await _ventaRepositorio.ObtenerPorIdAsync(request.IdVentas, cancellationToken);
        if (venta == null)
        {
            throw new InvalidOperationException($"No se encontró la venta con ID {request.IdVentas}");
        }

        // 2. Obtener idEmpresa (del request o del token)
        var idEmpresa = request.idEmpresa ?? idEmpresaDelToken;

        // 3. Calcular idTipoCliente
        var idTipoCliente = CalcularIdTipoCliente(venta);

        // 4. Obtener datos del cliente titular (usado principalmente para el certificado)
        var datosTitular = await ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        
        // 5. Obtener datos del interviniente de facturación
        var intervinienteFacturacion = await _intervinienteRepositorio.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion, cancellationToken);

        // 6. Obtener documentos (buscar certificado)
        var documentos = await _documentoRepositorio.ObtenerPorIdVentasAsync(request.IdVentas, cancellationToken);
        var documentoCertificado = documentos.FirstOrDefault(d => 
            d.IdCatTipoDocumento == IdCatTipoDocumentoCertificado && d.Activo);

        // 7. Obtener métodos de pago del cliente contratante
        var metodosPago = await ObtenerMetodosPagoAsync(venta, cancellationToken);
        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);

        // 8. Extraer datos del método de pago (JSON)
        var (idTipoPago, tipoCuenta, numeroCuenta) = ExtraerDatosMetodoPago(metodoPagoActivo);

        // 9. Construir NumeroPoliza
        var numeroPoliza = documentoCertificado?.NumeroCertificado != null
            ? $"POL-{documentoCertificado.NumeroCertificado}"
            : null;

        // 10. Obtener NombrePlan desde servicio externo
        var nombrePlan = await ObtenerNombrePlanAsync(venta.IdPlan, idEmpresa, cancellationToken);

        // 11. Construir el request enriquecido
        var requestEnriquecido = new GenerarCertificadoRequest(
            idEmpresa: idEmpresa.HasValue ? (long?)idEmpresa.Value : null,
            idTipoCliente: idTipoCliente,
            idPlan: venta.IdPlan,
            idTipoPago: idTipoPago,
            NombresCompletos: datosTitular.NombresCompletos,
            SoloNombres: datosTitular.Nombres,
            SoloApellidos: datosTitular.Apellidos,
            NumeroIdentificacion: datosTitular.NumeroIdentificacion,
            TipoIdentificacion: datosTitular.TipoIdentificacion,
            TipoIdentificacion2: datosTitular.TipoIdentificacion2,
            NumeroIdentificacion2: intervinienteFacturacion?.NumeroIdentificacion,
            FechaNacimiento: datosTitular.FechaNacimiento,
            NombrePlan: nombrePlan,
            NumeroPoliza: numeroPoliza,
            PrecioMensual: venta.Monto,
            HtmlCoberturas: null, // Se obtiene automáticamente en GenerarCertificadoCasoDeUso
            TipoCuenta: tipoCuenta,
            NumeroCuenta: numeroCuenta,
            DirectorioBase: null, // Se obtiene automáticamente del servicio de imágenes
            EstadoVentaCodigo: venta.IdCatEstado,
            NumeroCertificado: documentoCertificado?.NumeroCertificado,
            IdVentas: request.IdVentas,
            IdGeneradoPorUsuario: documentoCertificado?.IdGeneradoPorUsuario
        );
        
        return requestEnriquecido;
    }

    /// <summary>
    /// Calcula el idTipoCliente comparando los IDs de cliente contratante y titular
    /// </summary>
    private static long CalcularIdTipoCliente(Venta venta)
    {
        // Si IdClienteTipoContratante == IdClienteTipoTitular → idTipoCliente = 1
        // Si IdClienteTipoContratante != IdClienteTipoTitular → idTipoCliente = 2
        return venta.IdClienteTipoContratante == venta.IdClienteTipoTitular ? 1 : 2;
    }

    /// <summary>
    /// Obtiene los datos del cliente (interviniente + fecha de nacimiento)
    /// </summary>
    private async Task<DatosCliente> ObtenerDatosClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        var cliente = await _clienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);
        if (cliente == null)
        {
            throw new InvalidOperationException($"No se encontró el cliente con ID {idCliente}");
        }

        var interviniente = await _intervinienteRepositorio.ObtenerPorIdAsync(
            cliente.IdIntervinientes, cancellationToken);
        if (interviniente == null)
        {
            throw new InvalidOperationException($"No se encontró el interviniente con ID {cliente.IdIntervinientes}");
        }

        var nombresCompletos = !string.IsNullOrWhiteSpace(interviniente.Nombres) ||
                              !string.IsNullOrWhiteSpace(interviniente.Apellidos)
            ? $"{interviniente.Nombres} {interviniente.Apellidos}".Trim()
            : interviniente.RazonSocial;

        return new DatosCliente
        {
            Nombres = interviniente.Nombres,
            Apellidos = interviniente.Apellidos,
            NombresCompletos = nombresCompletos,
            NumeroIdentificacion = interviniente.NumeroIdentificacion,
            TipoIdentificacion = interviniente.IdCatTipoIdentificacion,
            TipoIdentificacion2 = interviniente.IdCatTipoIdentificacion, // Por ahora igual, podría derivarse del catálogo
            FechaNacimiento = cliente.FechaNacimiento
        };
    }

    /// <summary>
    /// Obtiene los métodos de pago del cliente contratante (o titular si no hay del contratante)
    /// </summary>
    private async Task<List<MetodoPagoCliente>> ObtenerMetodosPagoAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        var filtros = new ConsultarMetodosPagoClienteFiltros
        {
            IdClientes = venta.IdClienteTipoContratante,
            Activo = true
        };

        var metodosPago = (await _metodoPagoClienteRepositorio.ConsultarTodosAsync(filtros, cancellationToken))
            .ToList();

        // Si no hay métodos de pago del contratante, intentar con el titular
        if (metodosPago.Count == 0 && venta.IdClienteTipoContratante != venta.IdClienteTipoTitular)
        {
            filtros.IdClientes = venta.IdClienteTipoTitular;
            metodosPago = (await _metodoPagoClienteRepositorio.ConsultarTodosAsync(filtros, cancellationToken))
                .ToList();
        }

        return metodosPago;
    }

    /// <summary>
    /// Extrae idTipoPago, TipoCuenta y NumeroCuenta del JSON de InformacionMetodoPago
    /// </summary>
    private static (long idTipoPago, string? tipoCuenta, string? numeroCuenta) ExtraerDatosMetodoPago(
        MetodoPagoCliente? metodoPago)
    {
        if (metodoPago == null || string.IsNullOrWhiteSpace(metodoPago.InformacionMetodoPago))
        {
            return (1, null, null); // Valor por defecto para idTipoPago
        }

        try
        {
            using var doc = JsonDocument.Parse(metodoPago.InformacionMetodoPago);
            var root = doc.RootElement;

            // Extraer idTipoPago
            long idTipoPago = 1; // Valor por defecto
            if (root.TryGetProperty("idTipoPago", out var idTipoPagoElement))
            {
                if (idTipoPagoElement.ValueKind == JsonValueKind.Number)
                {
                    idTipoPago = idTipoPagoElement.GetInt64();
                }
            }

            // Extraer TipoCuenta y NumeroCuenta si es transferencia bancaria
            string? tipoCuenta = null;
            string? numeroCuenta = null;

            if (root.TryGetProperty("TransferenciaBancaria", out var transferenciaElement))
            {
                tipoCuenta = transferenciaElement.TryGetProperty("TipoCuenta", out var tipoCuentaElement)
                    ? tipoCuentaElement.GetString()
                    : null;
                numeroCuenta = transferenciaElement.TryGetProperty("NumeroCuenta", out var numeroCuentaElement)
                    ? numeroCuentaElement.GetString()
                    : null;
            }
            // También verificar si viene directamente sin wrapper
            else if (root.TryGetProperty("TipoCuenta", out var tipoCuentaDirecto))
            {
                tipoCuenta = tipoCuentaDirecto.GetString();
                numeroCuenta = root.TryGetProperty("NumeroCuenta", out var numeroCuentaDirecto)
                    ? numeroCuentaDirecto.GetString()
                    : null;
            }

            return (idTipoPago, tipoCuenta, numeroCuenta);
        }
        catch (JsonException)
        {
            // Log del error pero continuar con valores por defecto
            // Si hay error al deserializar, usar valores por defecto
            return (1, null, null);
        }
    }

    /// <summary>
    /// Obtiene el nombre del plan desde el servicio de catálogos
    /// </summary>
    private async Task<string?> ObtenerNombrePlanAsync(
        int idPlan,
        int? idEmpresa,
        CancellationToken cancellationToken)
    {
        if (!idEmpresa.HasValue)
        {
            return null;
        }

        try
        {
            // Convertir int a long para compatibilidad con IServicioCatalogos que espera long
            var plan = await _servicioCatalogos.ObtenerPlanPorIdAsync(idPlan, idEmpresa.Value, cancellationToken);
            return plan?.Nombre;
        }
        catch (Exception ex)
        {
            _logger.Error(
                $"No se pudo obtener el nombre del plan {idPlan} desde el servicio de catálogos",
                ex,
                new Dictionary<string, string>
                {
                    { "IdPlan", idPlan.ToString() },
                    { "IdEmpresa", idEmpresa.Value.ToString() }
                });
            return null;
        }
    }

    /// <summary>
    /// Datos del cliente para construir el request
    /// </summary>
    private class DatosCliente
    {
        public string? Nombres { get; set; }
        public string? Apellidos { get; set; }
        public string? NombresCompletos { get; set; }
        public string? NumeroIdentificacion { get; set; }
        public string? TipoIdentificacion { get; set; }
        public string? TipoIdentificacion2 { get; set; }
        public DateTime? FechaNacimiento { get; set; }
    }
}
