using System.Text.Json;
using System.Text;
using Grpc.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.MetodosPago;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Contratos;
using SaludSa.Compartido.Grpc.Contratos;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para enriquecer un GenerarCertificadoRequest desde los datos de una venta existente
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaServicio : IEnriquecerCertificadoRequestDesdeVentaServicio
{
    private const string IdCatTipoDocumentoCertificado = "CERTIFICADO";
    
    private readonly DependenciasRepositoriosVenta _repositorios;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly IUsuariosGrpcClient _usuariosGrpcClient;
    private readonly ICatalogosGrpcClient _catalogosGrpcClient;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public EnriquecerCertificadoRequestDesdeVentaServicio(
        DependenciasRepositoriosVenta repositorios,
        IServicioCatalogos servicioCatalogos,
        IUsuariosGrpcClient usuariosGrpcClient,
        ICatalogosGrpcClient catalogosGrpcClient,
        ILoggerPort loggerEventGrid,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _usuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
        _catalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <summary>
    /// Dependencias agrupadas de repositorios para reducir parámetros del constructor
    /// </summary>
    public class DependenciasRepositoriosVenta
    {
        public IVentaRepositorio VentaRepositorio { get; }
        public IClienteRepositorio ClienteRepositorio { get; }
        public IIntervinienteRepositorio IntervinienteRepositorio { get; }
        public IDocumentoRepositorio DocumentoRepositorio { get; }
        public IMetodoPagoClienteRepositorio MetodoPagoClienteRepositorio { get; }

        public DependenciasRepositoriosVenta(
            IVentaRepositorio ventaRepositorio,
            IClienteRepositorio clienteRepositorio,
            IIntervinienteRepositorio intervinienteRepositorio,
            IDocumentoRepositorio documentoRepositorio,
            IMetodoPagoClienteRepositorio metodoPagoClienteRepositorio)
        {
            VentaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
            ClienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
            IntervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
            DocumentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
            MetodoPagoClienteRepositorio = metodoPagoClienteRepositorio ?? throw new ArgumentNullException(nameof(metodoPagoClienteRepositorio));
        }
    }

    public async Task<GenerarCertificadoRequest> EnriquecerDesdeVentaAsync(
        GenerarCertificadoDesdeVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Obtener la venta
        var venta = await _repositorios.VentaRepositorio.ObtenerPorIdAsync(request.IdVentas, cancellationToken);
        if (venta == null)
        {
            throw new InvalidOperationException($"No se encontró la venta con ID {request.IdVentas}");
        }

        // 2. Obtener idEmpresa (IdAffinity) desde CompaniaNegocio usando gRPC
        int? idEmpresa = null;
        try
        {
            var (idAffinity, encontrado) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                venta.IdCompania,
                cancellationToken);

            if (encontrado && idAffinity.HasValue)
            {
                idEmpresa = idAffinity.Value;
            }
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound || ex.StatusCode == StatusCode.Unavailable)
        {
            _loggerEventGrid.Warning(
                "No se pudo obtener IdAffinity desde CompaniaNegocio mediante gRPC",
                new Dictionary<string, string>
                {
                    { "IdVentas", request.IdVentas.ToString() },
                    { "IdCompania", venta.IdCompania.ToString() },
                    { "StatusCode", ex.StatusCode.ToString() }
                });
            // Continuar con idEmpresa null, el flujo manejará este caso
        }

        // 3. Calcular idTipoCliente
        var idTipoCliente = CalcularIdTipoCliente(venta);

        // 4. Obtener datos del cliente titular (usado principalmente para el certificado)
        var datosTitular = await ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        
        // 5. Obtener datos del interviniente de facturación
        var intervinienteFacturacion = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion, cancellationToken);

        // 6. Obtener documentos (buscar certificado)
        var documentos = await _repositorios.DocumentoRepositorio.ObtenerPorIdVentasAsync(request.IdVentas, cancellationToken);
        var documentoCertificado = documentos.FirstOrDefault(d => 
            d.IdCatTipoDocumento == IdCatTipoDocumentoCertificado && d.Activo);

        // 7. Obtener métodos de pago del cliente contratante
        var metodosPago = await ObtenerMetodosPagoAsync(venta, cancellationToken);
        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);

        // 8. Extraer datos del método de pago (JSON)
        var (idTipoPago, tipoCuenta, numeroCuenta) = ExtraerDatosMetodoPago(metodoPagoActivo);

        // 9. Construir NumeroPoliza desde IdContratoAffinity (contract_id de Affinity)
        var numeroPoliza = documentoCertificado?.IdContratoAffinity != null
            ? documentoCertificado.IdContratoAffinity.Value.ToString()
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
        var cliente = await _repositorios.ClienteRepositorio.ObtenerPorIdAsync(idCliente, cancellationToken);
        if (cliente == null)
        {
            throw new InvalidOperationException($"No se encontró el cliente con ID {idCliente}");
        }

        var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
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

        var metodosPago = (await _repositorios.MetodoPagoClienteRepositorio.ConsultarTodosAsync(filtros, cancellationToken))
            .ToList();

        // Si no hay métodos de pago del contratante, intentar con el titular
        if (metodosPago.Count == 0 && venta.IdClienteTipoContratante != venta.IdClienteTipoTitular)
        {
            filtros.IdClientes = venta.IdClienteTipoTitular;
            metodosPago = (await _repositorios.MetodoPagoClienteRepositorio.ConsultarTodosAsync(filtros, cancellationToken))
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
            if (root.TryGetProperty("idTipoPago", out var idTipoPagoElement) &&
                idTipoPagoElement.ValueKind == JsonValueKind.Number)
            {
                idTipoPago = idTipoPagoElement.GetInt64();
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
            _loggerEventGrid.Error(
                "Error al obtener el nombre del plan desde el servicio de catálogos",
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
    /// Enriquece un GenerarCertificadoRequest desde una venta con registro en Affinity.
    /// Consulta el catálogo de planes para determinar si usar registrar-persona o registrar-bienes.
    /// Obtiene el número de certificado y el id de contrato desde Affinity.
    /// </summary>
    public async Task<GenerarCertificadoRequest> EnriquecerDesdeVentaConRegistroAsync(
        GenerarCertificadoDesdeVentaRequest request,
        Guid? idUsuario,
        CancellationToken cancellationToken = default)
    {
        // 1. Obtener la venta
        var venta = await _repositorios.VentaRepositorio.ObtenerPorIdAsync(request.IdVentas, cancellationToken);
        if (venta == null)
        {
            throw new InvalidOperationException($"No se encontró la venta con ID {request.IdVentas}");
        }

        // 2. Obtener idEmpresa (IdAffinity) desde CompaniaNegocio usando gRPC
        int? idEmpresa = null;
        try
        {
            var (idAffinity, encontrado) = await _usuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                venta.IdCompania,
                cancellationToken);

            if (encontrado && idAffinity.HasValue)
            {
                idEmpresa = idAffinity.Value;
            }
        }
        catch (RpcException ex) when (ex.StatusCode == StatusCode.NotFound || ex.StatusCode == StatusCode.Unavailable)
        {
            _loggerEventGrid.Warning(
                "No se pudo obtener IdAffinity desde CompaniaNegocio mediante gRPC",
                new Dictionary<string, string>
                {
                    { "IdVentas", request.IdVentas.ToString() },
                    { "IdCompania", venta.IdCompania.ToString() },
                    { "StatusCode", ex.StatusCode.ToString() }
                });
            throw new InvalidOperationException($"No se pudo obtener IdAffinity del Sponsor para la venta {request.IdVentas}");
        }

        if (!idEmpresa.HasValue)
        {
            throw new InvalidOperationException($"No se encontró IdAffinity del Sponsor para la venta {request.IdVentas}");
        }

        // 3. Consultar catálogo de planes para determinar si es bien o persona
        var esPersona = await DeterminarTipoPlanAsync(idEmpresa.Value, venta.IdProducto, venta.IdPlan, cancellationToken);

        // 4. Obtener datos del cliente titular
        var datosTitular = await ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        
        // 5. Obtener datos del interviniente de facturación
        var intervinienteFacturacion = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion, cancellationToken);

        // 6. Obtener métodos de pago del cliente contratante
        var metodosPago = await ObtenerMetodosPagoAsync(venta, cancellationToken);
        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);

        // 7. Extraer datos del método de pago (JSON)
        var (idTipoPago, tipoCuenta, numeroCuenta) = ExtraerDatosMetodoPago(metodoPagoActivo);

        // 8. Calcular idTipoCliente
        var idTipoCliente = CalcularIdTipoCliente(venta);

        // 9. Obtener cliente titular para obtener género
        var clienteTitular = await _repositorios.ClienteRepositorio.ObtenerPorIdAsync(
            venta.IdClienteTipoTitular, cancellationToken);

        // 10. Registrar en Affinity (persona o bienes) para obtener número de certificado y id de contrato
        string? numeroCertificado = null;
        long? idContratoAffinity = null;

        if (esPersona)
        {
            var resultadoPersona = await RegistrarPersonaEnAffinityAsync(
                venta,
                datosTitular,
                intervinienteFacturacion,
                clienteTitular,
                idEmpresa.Value,
                metodoPagoActivo,
                cancellationToken);
            
            numeroCertificado = resultadoPersona.NumeroCertificado;
            idContratoAffinity = resultadoPersona.VentaId;
        }
        else
        {
            var resultadoBienes = await RegistrarBienesEnAffinityAsync(
                venta,
                datosTitular,
                intervinienteFacturacion,
                clienteTitular,
                idEmpresa.Value,
                metodoPagoActivo,
                cancellationToken);
            
            numeroCertificado = resultadoBienes.NumeroCertificado;
            idContratoAffinity = resultadoBienes.ContratoId;
        }

        // 10. Construir NumeroPoliza desde IdContratoAffinity
        var numeroPoliza = idContratoAffinity?.ToString();

        // 11. Obtener NombrePlan desde servicio externo
        var nombrePlan = await ObtenerNombrePlanAsync(venta.IdPlan, idEmpresa, cancellationToken);

        // 12. Construir el request enriquecido
        var requestEnriquecido = new GenerarCertificadoRequest(
            idEmpresa: idEmpresa.Value,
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
            NumeroCertificado: numeroCertificado,
            IdVentas: request.IdVentas,
            IdGeneradoPorUsuario: idUsuario, // Se obtiene del token del usuario
            IdContratoAffinity: idContratoAffinity.HasValue ? (int?)idContratoAffinity.Value : null
        );
        
        return requestEnriquecido;
    }

    /// <summary>
    /// Determina si el plan es de tipo "persona" o "bienes" consultando el catálogo de planes
    /// </summary>
    private async Task<bool> DeterminarTipoPlanAsync(
        long idSponsor,
        int idProducto,
        int idPlan,
        CancellationToken cancellationToken)
    {
        try
        {
            var catalogosBaseUrl = _configuration["CatalogosApi:BaseUrl"];
            if (string.IsNullOrWhiteSpace(catalogosBaseUrl))
            {
                throw new InvalidOperationException("La configuración 'CatalogosApi:BaseUrl' no está definida");
            }

            var httpClient = _httpClientFactory.CreateClient();
            httpClient.BaseAddress = new Uri(catalogosBaseUrl);
            httpClient.Timeout = TimeSpan.FromSeconds(30);

            var requestBody = new
            {
                idSponsor = idSponsor,
                idProductos = new[] { (long)idProducto }
            };

            var jsonBody = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync("/api/catalogos/v1/catalogo/planes", content, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new InvalidOperationException(
                    $"Error al consultar catálogo de planes: HTTP {(int)response.StatusCode} - {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var planesResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);

            // Buscar el plan específico por idPlan
            if (planesResponse.TryGetProperty("datos", out var datosElement) &&
                datosElement.TryGetProperty("planes", out var planesElement) &&
                planesElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var plan in planesElement.EnumerateArray())
                {
                    if (plan.TryGetProperty("id", out var planIdElement))
                    {
                        var planId = planIdElement.GetInt64();
                        if (planId == idPlan)
                        {
                            // Buscar plan_product_type_name en metadata o directamente
                            if (plan.TryGetProperty("metadata", out var metadataElement))
                            {
                                if (metadataElement.TryGetProperty("tipoProducto", out var tipoProductoElement))
                                {
                                    var tipoProducto = tipoProductoElement.GetString();
                                    return tipoProducto?.Equals("PERSONA", StringComparison.OrdinalIgnoreCase) == true;
                                }
                            }

                            // Si no está en metadata, buscar directamente en el plan
                            if (plan.TryGetProperty("tipoCliente", out var tipoClienteElement))
                            {
                                var tipoCliente = tipoClienteElement.GetString();
                                return tipoCliente?.Equals("NATURAL", StringComparison.OrdinalIgnoreCase) == true;
                            }
                        }
                    }
                }
            }

            // Por defecto, asumir que es persona si no se puede determinar
            _loggerEventGrid.Warning(
                "No se pudo determinar el tipo de plan, se asume PERSONA por defecto",
                new Dictionary<string, string>
                {
                    { "IdSponsor", idSponsor.ToString() },
                    { "IdProducto", idProducto.ToString() },
                    { "IdPlan", idPlan.ToString() }
                });
            return true;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al determinar tipo de plan",
                ex,
                new Dictionary<string, string>
                {
                    { "IdSponsor", idSponsor.ToString() },
                    { "IdProducto", idProducto.ToString() },
                    { "IdPlan", idPlan.ToString() }
                });
            // Por defecto, asumir que es persona
            return true;
        }
    }

    /// <summary>
    /// Convierte un código de catálogo de provincia a ID de Affinity
    /// </summary>
    private async Task<int?> ConvertirCodigoProvinciaAIdAffinityAsync(
        string codigoProvincia,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoProvincia))
        {
            return null;
        }

        try
        {
            var respuesta = await _catalogosGrpcClient.ObtenerProvinciasAsync<JsonElement>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null)
            {
                return null;
            }

            foreach (var provincia in respuesta.Datos)
            {
                if (provincia.TryGetProperty("code", out var codeElement) &&
                    codeElement.GetString()?.Equals(codigoProvincia, StringComparison.OrdinalIgnoreCase) == true)
                {
                    if (provincia.TryGetProperty("id", out var idElement))
                    {
                        return idElement.GetInt32();
                    }
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al convertir código de provincia a ID de Affinity",
                ex,
                new Dictionary<string, string> { { "CodigoProvincia", codigoProvincia } });
            return null;
        }
    }

    /// <summary>
    /// Convierte un código de catálogo de ciudad a ID de Affinity
    /// </summary>
    private async Task<int?> ConvertirCodigoCiudadAIdAffinityAsync(
        string codigoCiudad,
        int provinciaIdAffinity,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            return null;
        }

        try
        {
            var respuesta = await _catalogosGrpcClient.ObtenerCiudadesAsync<JsonElement>(provinciaIdAffinity, cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null)
            {
                return null;
            }

            // Buscar por código o nombre (ya que algunos catálogos pueden no tener código)
            foreach (var ciudad in respuesta.Datos)
            {
                // Intentar buscar por código primero
                if (ciudad.TryGetProperty("code", out var codeElement) &&
                    codeElement.GetString()?.Equals(codigoCiudad, StringComparison.OrdinalIgnoreCase) == true)
                {
                    if (ciudad.TryGetProperty("id", out var idElement))
                    {
                        return idElement.GetInt32();
                    }
                }
                // Si no hay código, buscar por nombre (último recurso)
                else if (ciudad.TryGetProperty("name", out var nameElement) &&
                         nameElement.GetString()?.Equals(codigoCiudad, StringComparison.OrdinalIgnoreCase) == true)
                {
                    if (ciudad.TryGetProperty("id", out var idElement))
                    {
                        return idElement.GetInt32();
                    }
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al convertir código de ciudad a ID de Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { "CodigoCiudad", codigoCiudad },
                    { "ProvinciaIdAffinity", provinciaIdAffinity.ToString() }
                });
            return null;
        }
    }

    /// <summary>
    /// Convierte un código de catálogo de género a ID de Affinity
    /// </summary>
    private async Task<int?> ConvertirCodigoGeneroAIdAffinityAsync(
        string codigoGenero,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoGenero))
        {
            return null;
        }

        try
        {
            var respuesta = await _catalogosGrpcClient.ObtenerGenerosAsync<JsonElement>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null)
            {
                return null;
            }

            foreach (var genero in respuesta.Datos)
            {
                // Buscar por código o nombre
                if ((genero.TryGetProperty("code", out var codeElement) &&
                     codeElement.GetString()?.Equals(codigoGenero, StringComparison.OrdinalIgnoreCase) == true) ||
                    (genero.TryGetProperty("name", out var nameElement) &&
                     nameElement.GetString()?.Equals(codigoGenero, StringComparison.OrdinalIgnoreCase) == true))
                {
                    if (genero.TryGetProperty("id", out var idElement))
                    {
                        return idElement.GetInt32();
                    }
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al convertir código de género a ID de Affinity",
                ex,
                new Dictionary<string, string> { { "CodigoGenero", codigoGenero } });
            return null;
        }
    }

    /// <summary>
    /// Obtiene el IdAffinity del vendedor desde el servicio de usuarios
    /// NOTA: Actualmente no hay método gRPC disponible para obtener usuario por ID con IdAffinity
    /// Se retorna null y se usa un valor por defecto en el request
    /// </summary>
    private Task<int?> ObtenerIdAffinityVendedorAsync(
        Guid idVendedor,
        CancellationToken cancellationToken)
    {
        // TODO: Implementar cuando esté disponible el método gRPC para obtener usuario por ID con IdAffinity
        // Por ahora retornamos null y se usará un valor por defecto
        _loggerEventGrid.Warning(
            "No se puede obtener IdAffinity del vendedor, se usará valor por defecto",
            new Dictionary<string, string> { { "IdVendedor", idVendedor.ToString() } });
        return Task.FromResult<int?>(null);
    }

    /// <summary>
    /// Obtiene el IdAffinity de la zona desde el servicio de usuarios
    /// NOTA: El proto de ZonaRespuestaGrpc no incluye IdAffinity actualmente
    /// Se retorna null y se usa null en el request (campo opcional)
    /// </summary>
    private Task<int?> ObtenerIdAffinityZonaAsync(
        Guid idJerarquiaZona,
        CancellationToken cancellationToken)
    {
        // TODO: Implementar cuando el proto incluya IdAffinity en ZonaRespuestaGrpc
        // Por ahora retornamos null (el campo zonificacionId es opcional en el request)
        return Task.FromResult<int?>(null);
    }

    /// <summary>
    /// Obtiene los datos de teléfono desde el interviniente
    /// Retorna (telefono, tipoTelefonoAcronimo, tipoTelefonoId)
    /// Lanza excepción si no hay teléfono disponible
    /// </summary>
    private static (string Telefono, string TipoTelefonoAcronimo, int TipoTelefonoId) ObtenerDatosTelefono(
        Interviniente? interviniente)
    {
        if (interviniente == null)
        {
            throw new InvalidOperationException("No se puede obtener teléfono: el interviniente es null");
        }

        // Priorizar celular sobre teléfono fijo
        if (!string.IsNullOrWhiteSpace(interviniente.Celular))
        {
            return (interviniente.Celular.Trim(), "CEL", 1);
        }

        if (!string.IsNullOrWhiteSpace(interviniente.Telefono))
        {
            return (interviniente.Telefono.Trim(), "TEL", 2);
        }

        throw new InvalidOperationException("No se puede obtener teléfono: el interviniente no tiene celular ni teléfono");
    }

    /// <summary>
    /// Convierte un código de tipo de cuenta a ID de Affinity
    /// </summary>
    private async Task<int?> ConvertirCodigoTipoCuentaAIdAffinityAsync(
        string? codigoTipoCuenta,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoTipoCuenta))
        {
            return null;
        }

        try
        {
            var respuesta = await _catalogosGrpcClient.ObtenerTiposCuentaAsync<JsonElement>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null)
            {
                return null;
            }

            foreach (var tipoCuenta in respuesta.Datos)
            {
                // Buscar por código o nombre
                if ((tipoCuenta.TryGetProperty("code", out var codeElement) &&
                     codeElement.GetString()?.Equals(codigoTipoCuenta, StringComparison.OrdinalIgnoreCase) == true) ||
                    (tipoCuenta.TryGetProperty("name", out var nameElement) &&
                     nameElement.GetString()?.Equals(codigoTipoCuenta, StringComparison.OrdinalIgnoreCase) == true))
                {
                    if (tipoCuenta.TryGetProperty("id", out var idElement))
                    {
                        return idElement.GetInt32();
                    }
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al convertir código de tipo de cuenta a ID de Affinity",
                ex,
                new Dictionary<string, string> { { "CodigoTipoCuenta", codigoTipoCuenta ?? string.Empty } });
            return null;
        }
    }

    /// <summary>
    /// Obtiene el código de identificación desde el catálogo de Affinity
    /// Busca el tipo de identificación por código o nombre y retorna el código de Affinity
    /// </summary>
    private async Task<string?> ObtenerCodigoIdentificacionDesdeCatalogoAsync(
        string? codigoTipoIdentificacion,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(codigoTipoIdentificacion))
        {
            return null;
        }

        try
        {
            var respuesta = await _catalogosGrpcClient.ObtenerTiposIdentificacionAsync<JsonElement>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null)
            {
                return null;
            }

            foreach (var tipoIdentificacion in respuesta.Datos)
            {
                // Buscar por código (comparación case-insensitive)
                if (tipoIdentificacion.TryGetProperty("code", out var codeElement))
                {
                    var codeValue = codeElement.GetString();
                    if (codeValue?.Equals(codigoTipoIdentificacion, StringComparison.OrdinalIgnoreCase) == true)
                    {
                        // Retornar el código de Affinity (que puede ser el mismo o diferente)
                        return codeValue;
                    }
                }
                
                // También buscar por nombre como alternativa
                if (tipoIdentificacion.TryGetProperty("name", out var nameElement))
                {
                    var nameValue = nameElement.GetString();
                    if (nameValue?.Equals(codigoTipoIdentificacion, StringComparison.OrdinalIgnoreCase) == true)
                    {
                        // Si encontramos por nombre, retornar el código
                        if (tipoIdentificacion.TryGetProperty("code", out var codeFromName))
                        {
                            return codeFromName.GetString();
                        }
                    }
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener código de identificación desde catálogo de Affinity",
                ex,
                new Dictionary<string, string> { { "CodigoTipoIdentificacion", codigoTipoIdentificacion ?? string.Empty } });
            return null;
        }
    }

    /// <summary>
    /// Registra una persona en Affinity y retorna el número de certificado y el id de contrato
    /// </summary>
    private async Task<(string? NumeroCertificado, long? VentaId)> RegistrarPersonaEnAffinityAsync(
        Venta venta,
        DatosCliente datosTitular,
        Interviniente? intervinienteFacturacion,
        Cliente? clienteTitular,
        long idSponsor,
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken)
    {
        try
        {
            var catalogosBaseUrl = _configuration["CatalogosApi:BaseUrl"];
            if (string.IsNullOrWhiteSpace(catalogosBaseUrl))
            {
                throw new InvalidOperationException("La configuración 'CatalogosApi:BaseUrl' no está definida");
            }

            // Obtener valores dinámicos
            var intervinienteTitular = intervinienteFacturacion ?? 
                (clienteTitular != null ? await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
                    clienteTitular.IdIntervinientes, cancellationToken) : null);

            // Validar que tenemos los datos necesarios
            if (intervinienteTitular == null)
            {
                throw new InvalidOperationException("No se puede registrar persona: el interviniente titular es requerido");
            }

            if (string.IsNullOrWhiteSpace(intervinienteTitular.IdCatProvincia))
            {
                throw new InvalidOperationException("No se puede registrar persona: la provincia del interviniente es requerida");
            }

            if (string.IsNullOrWhiteSpace(intervinienteTitular.IdCatCiudad))
            {
                throw new InvalidOperationException("No se puede registrar persona: la ciudad del interviniente es requerida");
            }

            if (clienteTitular == null || string.IsNullOrWhiteSpace(clienteTitular.IdCatGenero))
            {
                throw new InvalidOperationException("No se puede registrar persona: el género del cliente titular es requerido");
            }

            // Convertir códigos de catálogo a IDs de Affinity
            var provinciaIdAffinity = await ConvertirCodigoProvinciaAIdAffinityAsync(
                intervinienteTitular.IdCatProvincia, cancellationToken);
            
            if (!provinciaIdAffinity.HasValue)
            {
                throw new InvalidOperationException($"No se pudo convertir el código de provincia '{intervinienteTitular.IdCatProvincia}' a ID de Affinity");
            }

            var ciudadIdAffinity = await ConvertirCodigoCiudadAIdAffinityAsync(
                intervinienteTitular.IdCatCiudad, provinciaIdAffinity.Value, cancellationToken);
            
            if (!ciudadIdAffinity.HasValue)
            {
                throw new InvalidOperationException($"No se pudo convertir el código de ciudad '{intervinienteTitular.IdCatCiudad}' a ID de Affinity");
            }

            var generoIdAffinity = await ConvertirCodigoGeneroAIdAffinityAsync(
                clienteTitular.IdCatGenero, cancellationToken);
            
            if (!generoIdAffinity.HasValue)
            {
                throw new InvalidOperationException($"No se pudo convertir el código de género '{clienteTitular.IdCatGenero}' a ID de Affinity");
            }

            var vendedorIdAffinity = await ObtenerIdAffinityVendedorAsync(venta.IdVendedor, cancellationToken);
            if (!vendedorIdAffinity.HasValue)
            {
                throw new InvalidOperationException($"No se pudo obtener el IdAffinity del vendedor con ID {venta.IdVendedor}");
            }

            var zonificacionIdAffinity = await ObtenerIdAffinityZonaAsync(venta.IdJerarquiaZona, cancellationToken);

            // Obtener datos de teléfono
            var (telefono, tipoTelefonoAcronimo, _) = ObtenerDatosTelefono(intervinienteTitular);

            // Validar email
            var email = intervinienteTitular.CorreoElectronico ?? intervinienteFacturacion?.CorreoElectronico;
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new InvalidOperationException("No se puede registrar persona: el email es requerido");
            }

            // Validar dirección
            if (string.IsNullOrWhiteSpace(intervinienteTitular.Direccion))
            {
                throw new InvalidOperationException("No se puede registrar persona: la dirección es requerida");
            }

            // Extraer datos del método de pago
            var (_, tipoCuenta, numeroCuenta) = ExtraerDatosMetodoPago(metodoPagoActivo);
            
            if (string.IsNullOrWhiteSpace(numeroCuenta))
            {
                throw new InvalidOperationException("No se puede registrar persona: el número de cuenta es requerido");
            }

            var tipoCuentaIdAffinity = await ConvertirCodigoTipoCuentaAIdAffinityAsync(tipoCuenta, cancellationToken);
            if (!tipoCuentaIdAffinity.HasValue)
            {
                throw new InvalidOperationException($"No se pudo convertir el código de tipo de cuenta '{tipoCuenta}' a ID de Affinity");
            }

            // Validar fecha de nacimiento
            if (!datosTitular.FechaNacimiento.HasValue)
            {
                throw new InvalidOperationException("No se puede registrar persona: la fecha de nacimiento es requerida");
            }

            // Construir el request para registrar persona
            var registrarPersonaRequest = new
            {
                codigoIdentificacion = datosTitular.TipoIdentificacion ?? "CED", // Valor por defecto razonable si no hay tipo
                identificacion = datosTitular.NumeroIdentificacion ?? string.Empty,
                nombre = datosTitular.Nombres ?? string.Empty,
                apellido = datosTitular.Apellidos ?? string.Empty,
                generoId = generoIdAffinity.Value,
                fechaNacimiento = datosTitular.FechaNacimiento.Value.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                provinciaId = provinciaIdAffinity.Value,
                vendedorId = vendedorIdAffinity.Value,
                zonificacionId = zonificacionIdAffinity,
                ciudadId = ciudadIdAffinity.Value,
                direccion = intervinienteTitular.Direccion,
                telefono = telefono,
                tipoTelefonoAcronimo = tipoTelefonoAcronimo,
                email = email,
                detallePlanId = venta.IdPlan,
                tipoCuentaId = tipoCuentaIdAffinity.Value,
                numeroCuenta = numeroCuenta,
                aceptacionDigital = true, // Hardcodeado: valor fijo del sistema
                titular = (object?)null
            };

            var jsonBody = JsonSerializer.Serialize(registrarPersonaRequest);
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.BaseAddress = new Uri(catalogosBaseUrl);
            httpClient.Timeout = TimeSpan.FromSeconds(30);

            var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
            var response = await httpClient.PostAsync("/api/catalogos/v1/registrar-persona", content, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new InvalidOperationException(
                    $"Error al registrar persona en Affinity: HTTP {(int)response.StatusCode} - {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var respuesta = JsonSerializer.Deserialize<JsonElement>(responseContent);

            string? numeroCertificado = null;
            long? ventaId = null;

            if (respuesta.TryGetProperty("datos", out var datosElement))
            {
                if (datosElement.TryGetProperty("numeroCertificado", out var certElement))
                {
                    numeroCertificado = certElement.GetString();
                }
                if (datosElement.TryGetProperty("ventaId", out var ventaIdElement))
                {
                    ventaId = ventaIdElement.GetInt64();
                }
            }

            return (numeroCertificado, ventaId);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al registrar persona en Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { "IdVentas", venta.IdVentas.ToString() },
                    { "IdPlan", venta.IdPlan.ToString() }
                });
            throw;
        }
    }

    /// <summary>
    /// Registra bienes en Affinity y retorna el número de certificado y el id de contrato
    /// </summary>
    private async Task<(string? NumeroCertificado, long? ContratoId)> RegistrarBienesEnAffinityAsync(
        Venta venta,
        DatosCliente datosTitular,
        Interviniente? intervinienteFacturacion,
        Cliente? clienteTitular,
        long idSponsor,
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken)
    {
        try
        {
            var catalogosBaseUrl = _configuration["CatalogosApi:BaseUrl"];
            if (string.IsNullOrWhiteSpace(catalogosBaseUrl))
            {
                throw new InvalidOperationException("La configuración 'CatalogosApi:BaseUrl' no está definida");
            }

            // Obtener valores dinámicos
            var intervinienteTitular = intervinienteFacturacion ?? 
                (clienteTitular != null ? await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
                    clienteTitular.IdIntervinientes, cancellationToken) : null);

            // Validar que tenemos los datos necesarios
            if (intervinienteTitular == null)
            {
                throw new InvalidOperationException("No se puede registrar propiedad: el interviniente titular es requerido");
            }

            if (string.IsNullOrWhiteSpace(intervinienteTitular.IdCatProvincia))
            {
                throw new InvalidOperationException("No se puede registrar propiedad: la provincia del interviniente es requerida");
            }

            if (string.IsNullOrWhiteSpace(intervinienteTitular.IdCatCiudad))
            {
                throw new InvalidOperationException("No se puede registrar propiedad: la ciudad del interviniente es requerida");
            }

            // Convertir códigos de catálogo a IDs de Affinity
            var provinciaIdAffinity = await ConvertirCodigoProvinciaAIdAffinityAsync(
                intervinienteTitular.IdCatProvincia, cancellationToken);
            
            if (!provinciaIdAffinity.HasValue)
            {
                throw new InvalidOperationException($"No se pudo convertir el código de provincia '{intervinienteTitular.IdCatProvincia}' a ID de Affinity");
            }

            var ciudadIdAffinity = await ConvertirCodigoCiudadAIdAffinityAsync(
                intervinienteTitular.IdCatCiudad, provinciaIdAffinity.Value, cancellationToken);
            
            if (!ciudadIdAffinity.HasValue)
            {
                throw new InvalidOperationException($"No se pudo convertir el código de ciudad '{intervinienteTitular.IdCatCiudad}' a ID de Affinity");
            }

            var vendedorIdAffinity = await ObtenerIdAffinityVendedorAsync(venta.IdVendedor, cancellationToken);
            if (!vendedorIdAffinity.HasValue)
            {
                throw new InvalidOperationException($"No se pudo obtener el IdAffinity del vendedor con ID {venta.IdVendedor}");
            }

            // Obtener datos de teléfono
            var (telefono, _, tipoTelefonoId) = ObtenerDatosTelefono(intervinienteTitular);

            // Validar email
            var email = intervinienteTitular.CorreoElectronico ?? intervinienteFacturacion?.CorreoElectronico;
            if (string.IsNullOrWhiteSpace(email))
            {
                throw new InvalidOperationException("No se puede registrar propiedad: el email es requerido");
            }

            // Validar dirección
            if (string.IsNullOrWhiteSpace(intervinienteTitular.Direccion))
            {
                throw new InvalidOperationException("No se puede registrar propiedad: la dirección es requerida");
            }

            // Extraer datos del método de pago
            var (_, tipoCuenta, numeroCuenta) = ExtraerDatosMetodoPago(metodoPagoActivo);
            
            if (string.IsNullOrWhiteSpace(numeroCuenta))
            {
                throw new InvalidOperationException("No se puede registrar propiedad: el número de cuenta es requerido");
            }

            var tipoCuentaIdAffinity = await ConvertirCodigoTipoCuentaAIdAffinityAsync(tipoCuenta, cancellationToken);
            if (!tipoCuentaIdAffinity.HasValue)
            {
                throw new InvalidOperationException($"No se pudo convertir el código de tipo de cuenta '{tipoCuenta}' a ID de Affinity");
            }

            // Obtener código de identificación desde catálogo de Affinity
            if (string.IsNullOrWhiteSpace(datosTitular.TipoIdentificacion))
            {
                throw new InvalidOperationException("No se puede registrar propiedad: el tipo de identificación es requerido");
            }

            var codigoIdentificacion = await ObtenerCodigoIdentificacionDesdeCatalogoAsync(
                datosTitular.TipoIdentificacion, cancellationToken);
            
            if (string.IsNullOrWhiteSpace(codigoIdentificacion))
            {
                throw new InvalidOperationException($"No se pudo obtener el código de identificación de Affinity para el tipo '{datosTitular.TipoIdentificacion}'");
            }

            // Construir el request para registrar propiedad/bienes
            var registrarPropiedadRequest = new
            {
                codigoIdentificacion = codigoIdentificacion,
                identificacion = datosTitular.NumeroIdentificacion ?? string.Empty,
                nombre = datosTitular.Nombres ?? string.Empty,
                apellido = datosTitular.Apellidos ?? string.Empty,
                fechaNacimiento = datosTitular.FechaNacimiento?.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                vendedorId = vendedorIdAffinity.Value,
                detallePlanId = venta.IdPlan,
                provinciaId = provinciaIdAffinity.Value,
                ciudadId = ciudadIdAffinity.Value,
                tipoCuentaId = tipoCuentaIdAffinity.Value,
                tieneCoberturaContenido = true, // Hardcodeado: requiere lógica de negocio para determinar desde plan/venta
                tieneCoberturaEstructura = false, // Hardcodeado: requiere lógica de negocio para determinar desde plan/venta
                estructuraId = (int?)null,
                nombreNegocio = (string?)null,
                direccion = intervinienteTitular.Direccion,
                email = email,
                cuentaOnlineId = (int?)null,
                anoConstruccion = (string?)null,
                numeroPisos = (int?)null,
                telefono = telefono,
                tipoTelefonoId = tipoTelefonoId,
                callesPrincipales = (string?)null,
                numeracion = (string?)null,
                facturacion = (object?)null,
                sucursales = (object?)null
            };

            var jsonBody = JsonSerializer.Serialize(registrarPropiedadRequest);
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.BaseAddress = new Uri(catalogosBaseUrl);
            httpClient.Timeout = TimeSpan.FromSeconds(30);

            var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
            var response = await httpClient.PostAsync("/api/catalogos/v1/registrar-propiedad", content, cancellationToken);

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new InvalidOperationException(
                    $"Error al registrar propiedad en Affinity: HTTP {(int)response.StatusCode} - {errorContent}");
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            var respuesta = JsonSerializer.Deserialize<JsonElement>(responseContent);

            string? numeroCertificado = null;
            long? contratoId = null;

            if (respuesta.TryGetProperty("datos", out var datosElement))
            {
                // Buscar numeroCertificado (puede venir como numeroCertificado o numero_certificado)
                if (datosElement.TryGetProperty("numeroCertificado", out var certElement) ||
                    datosElement.TryGetProperty("numero_certificado", out certElement))
                {
                    numeroCertificado = certElement.GetString();
                }
                
                // Buscar contratoId (puede venir como contratoId, contrato_id, o ContratoId)
                if (datosElement.TryGetProperty("contratoId", out var contratoIdElement) ||
                    datosElement.TryGetProperty("contrato_id", out contratoIdElement) ||
                    datosElement.TryGetProperty("ContratoId", out contratoIdElement))
                {
                    contratoId = contratoIdElement.GetInt64();
                }
            }

            return (numeroCertificado, contratoId);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al registrar propiedad en Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { "IdVentas", venta.IdVentas.ToString() },
                    { "IdPlan", venta.IdPlan.ToString() }
                });
            throw;
        }
    }

    /// <summary>
    /// Datos del cliente para construir el request
    /// </summary>
    private sealed class DatosCliente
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
