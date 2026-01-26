using System.Net.Http;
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
using SaludSa.Ventas.Infraestructura.Clientes;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para enriquecer un GenerarCertificadoRequest desde los datos de una venta existente
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaServicio : IEnriquecerCertificadoRequestDesdeVentaServicio
{
    private const string IdCatTipoDocumentoCertificado = "CERTIFICADO";
    
    // Constantes para claves de diccionarios de logging
    private const string IdVentas = "IdVentas";
    private const string StatusCode = "StatusCode";
    private const string IdPlan = "IdPlan";
    private const string IdSponsor = "IdSponsor";
    private const string IdProducto = "IdProducto";
    private const string CodigoProvincia = "CodigoProvincia";
    private const string IdAffinity = "IdAffinity";
    private const string StatusDetail = "StatusDetail";
    private const string CodigoCiudad = "CodigoCiudad";
    private const string ProvinciaIdAffinity = "ProvinciaIdAffinity";
    private const string NoAplica = "NO_APLICA";
    private const string Masculino = "MASCULINO";
    private const string IdIntervinienteTitular = "IdIntervinienteTitular";
    private const string CodigoProvinciaNormalizado = "CodigoProvinciaNormalizado";
    private const string CodigoCiudadNormalizado = "CodigoCiudadNormalizado";
    private const string CodigoProvinciaOriginal = "CodigoProvinciaOriginal";
    
    
    private readonly DependenciasRepositoriosVenta _repositorios;
    private readonly IServicioCatalogos _servicioCatalogos;
    private readonly DependenciasGrpcClientes _grpcClientes;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly IConfiguration _configuration;

    public EnriquecerCertificadoRequestDesdeVentaServicio(
        DependenciasRepositoriosVenta repositorios,
        IServicioCatalogos servicioCatalogos,
        DependenciasGrpcClientes grpcClientes,
        ILoggerPort loggerEventGrid,
        IHttpClientFactory httpClientFactory,
        IConfiguration configuration)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _servicioCatalogos = servicioCatalogos ?? throw new ArgumentNullException(nameof(servicioCatalogos));
        _grpcClientes = grpcClientes ?? throw new ArgumentNullException(nameof(grpcClientes));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _httpClientFactory = httpClientFactory ?? throw new ArgumentNullException(nameof(httpClientFactory));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <summary>
    /// Dependencias agrupadas de clientes gRPC para reducir parámetros del constructor
    /// </summary>
    public class DependenciasGrpcClientes
    {
        public IUsuariosGrpcClient UsuariosGrpcClient { get; }
        public ICatalogosGrpcClient CatalogosGrpcClient { get; }

        public DependenciasGrpcClientes(
            IUsuariosGrpcClient usuariosGrpcClient,
            ICatalogosGrpcClient catalogosGrpcClient)
        {
            UsuariosGrpcClient = usuariosGrpcClient ?? throw new ArgumentNullException(nameof(usuariosGrpcClient));
            CatalogosGrpcClient = catalogosGrpcClient ?? throw new ArgumentNullException(nameof(catalogosGrpcClient));
        }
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
        public IContactoRepositorio ContactoRepositorio { get; }

        public DependenciasRepositoriosVenta(
            IVentaRepositorio ventaRepositorio,
            IClienteRepositorio clienteRepositorio,
            IIntervinienteRepositorio intervinienteRepositorio,
            IDocumentoRepositorio documentoRepositorio,
            IMetodoPagoClienteRepositorio metodoPagoClienteRepositorio,
            IContactoRepositorio contactoRepositorio)
        {
            VentaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
            ClienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
            IntervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
            DocumentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
            MetodoPagoClienteRepositorio = metodoPagoClienteRepositorio ?? throw new ArgumentNullException(nameof(metodoPagoClienteRepositorio));
            ContactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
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
            var (idAffinity, encontrado) = await _grpcClientes.UsuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                venta.IdCompania,
                cancellationToken);

            if (encontrado && idAffinity.HasValue)
            {
                idEmpresa = idAffinity.Value;
            }
        }
        catch (RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound || ex.StatusCode == Grpc.Core.StatusCode.Unavailable)
        {
            _loggerEventGrid.Warning(
                "No se pudo obtener IdAffinity desde CompaniaNegocio mediante gRPC",
                new Dictionary<string, string>
                {
                    { IdVentas, request.IdVentas.ToString() },
                    { "IdCompania", venta.IdCompania.ToString() },
                    { StatusCode, ex.StatusCode.ToString() }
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

        // 10. Obtener nombre del plan desde servicio externo
        // Nota: En este método no necesitamos determinar el tipo de plan porque no registramos en Affinity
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
                    { IdPlan, idPlan.ToString() },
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
            var (idAffinity, encontrado) = await _grpcClientes.UsuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                venta.IdCompania,
                cancellationToken);

            if (encontrado && idAffinity.HasValue)
            {
                idEmpresa = idAffinity.Value;
            }
        }
        catch (RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound || ex.StatusCode == Grpc.Core.StatusCode.Unavailable)
        {
            _loggerEventGrid.Warning(
                "No se pudo obtener IdAffinity desde CompaniaNegocio mediante gRPC, se usará valor por defecto 9",
                new Dictionary<string, string>
                {
                    { IdVentas, request.IdVentas.ToString() },
                    { "IdCompania", venta.IdCompania.ToString() },
                    { StatusCode, ex.StatusCode.ToString() }
                });
            // Usar valor por defecto 9 para pruebas
            idEmpresa = 9;
        }

        if (!idEmpresa.HasValue)
        {
            _loggerEventGrid.Warning(
                "No se encontró IdAffinity del Sponsor, se usará valor por defecto 9",
                new Dictionary<string, string>
                {
                    { IdVentas, request.IdVentas.ToString() },
                    { "IdCompania", venta.IdCompania.ToString() }
                });
            // Usar valor por defecto 9 para pruebas
            idEmpresa = 9;
        }

        // 3. Consultar catálogo de planes-con-precios para determinar si es bien o persona y obtener nombre del plan
        var (esPersona, nombrePlanDesdeCatalogo) = await ObtenerTipoPlanYNombreDesdeCatalogoAsync(
            idEmpresa.Value, 
            venta.IdGrupoProducto, 
            venta.IdPlan, 
            cancellationToken);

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

        // 11. Usar nombre del plan obtenido del catálogo planes-con-precios, o fallback al método anterior
        var nombrePlan = nombrePlanDesdeCatalogo ?? await ObtenerNombrePlanAsync(venta.IdPlan, idEmpresa, cancellationToken);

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
    /// Obtiene el tipo de plan (persona/bienes) y el nombre del plan desde el catálogo planes-con-precios
    /// </summary>
    private async Task<(bool esPersona, string? nombrePlan)> ObtenerTipoPlanYNombreDesdeCatalogoAsync(
        long idSponsor,
        int idGrupoProducto,
        int idPlan,
        CancellationToken cancellationToken)
    {
        try
        {
            var httpClient = CrearHttpClientCatalogos();

            // Usar el endpoint planes-con-precios con IdGrupoProducto
            var requestBody = new
            {
                idSponsor = idSponsor,
                idGruposProducto = new[] { (long)idGrupoProducto }
            };

            var jsonBody = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync("/api/catalogos/v1/catalogo/planes-con-precios", content, cancellationToken);
            
            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                _loggerEventGrid.Warning(
                    $"El servicio de catálogos retornó un error HTTP {(int)response.StatusCode} al consultar planes-con-precios",
                    new Dictionary<string, string>
                    {
                        { StatusCode, ((int)response.StatusCode).ToString() },
                        { "ErrorContent", errorContent },
                        { IdSponsor, idSponsor.ToString() },
                        { "IdGrupoProducto", idGrupoProducto.ToString() },
                        { IdPlan, idPlan.ToString() }
                    });
                
                var esPersona = await DeterminarTipoPlanAsync(idSponsor, 0, idPlan, cancellationToken);
                return (esPersona, null);
            }

            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            
            if (string.IsNullOrWhiteSpace(responseContent))
            {
                _loggerEventGrid.Warning(
                    "El servicio de catálogos retornó una respuesta vacía desde planes-con-precios",
                    new Dictionary<string, string>
                    {
                        { IdSponsor, idSponsor.ToString() },
                        { "IdGrupoProducto", idGrupoProducto.ToString() },
                        { IdPlan, idPlan.ToString() }
                    });
                var esPersona = await DeterminarTipoPlanAsync(idSponsor, 0, idPlan, cancellationToken);
                return (esPersona, null);
            }

            JsonElement planesResponse;
            try
            {
                planesResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
            }
            catch (JsonException jsonEx)
            {
                _loggerEventGrid.Error(
                    "Error al deserializar respuesta JSON del catálogo planes-con-precios",
                    jsonEx,
                    new Dictionary<string, string>
                    {
                        { IdSponsor, idSponsor.ToString() },
                        { "IdGrupoProducto", idGrupoProducto.ToString() },
                        { IdPlan, idPlan.ToString() },
                        { "ResponseContent", responseContent.Length > 500 ? string.Concat(responseContent.AsSpan(0, 500), "...") : responseContent }
                    });
                var esPersona = await DeterminarTipoPlanAsync(idSponsor, 0, idPlan, cancellationToken);
                return (esPersona, null);
            }

            // Buscar el plan específico por idPlan en la respuesta
            var planesArray = ExtraerArrayPlanes(planesResponse);
            var resultado = BuscarPlanEnPlanesConPrecios(planesArray, idPlan);

            if (resultado.encontrado && resultado.esPersona.HasValue)
            {
                return (resultado.esPersona.Value, resultado.nombrePlan);
            }

            // Por defecto, asumir que es persona si no se puede determinar
            _loggerEventGrid.Warning(
                "No se pudo determinar el tipo de plan desde planes-con-precios, se asume PERSONA por defecto",
                new Dictionary<string, string>
                {
                            { IdSponsor, idSponsor.ToString() },
                    { "IdGrupoProducto", idGrupoProducto.ToString() },
                    { "IdPlan", idPlan.ToString() }
                });
            
            // Fallback al método anterior
            var esPersonaFallback = await DeterminarTipoPlanAsync(idSponsor, 0, idPlan, cancellationToken);
            return (esPersonaFallback, null);
        }
        catch (HttpRequestException httpEx)
        {
            _loggerEventGrid.Error(
                "El servicio de catálogos no está disponible (HTTP error) al consultar planes-con-precios. Usando fallback",
                httpEx,
                new Dictionary<string, string>
                {
                            { IdSponsor, idSponsor.ToString() },
                    { "IdGrupoProducto", idGrupoProducto.ToString() },
                    { "IdPlan", idPlan.ToString() }
                });
            
            // Fallback al método anterior
            var esPersona = await DeterminarTipoPlanAsync(idSponsor, 0, idPlan, cancellationToken);
            return (esPersona, null);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar planes-con-precios. Usando fallback",
                ex,
                new Dictionary<string, string>
                {
                            { IdSponsor, idSponsor.ToString() },
                    { "IdGrupoProducto", idGrupoProducto.ToString() },
                    { "IdPlan", idPlan.ToString() }
                });
            
            // Fallback al método anterior
            var esPersona = await DeterminarTipoPlanAsync(idSponsor, 0, idPlan, cancellationToken);
            return (esPersona, null);
        }
    }

    /// <summary>
    /// Busca el plan en una variante (mensual/anual) por planId
    /// </summary>
    private bool BuscarPlanEnVariante(JsonElement variante, int idPlanBuscado)
    {
        if (!variante.TryGetProperty("planId", out var planIdElement))
        {
            return false;
        }

        var planId = planIdElement.GetInt64();
        return planId == idPlanBuscado;
    }

    /// <summary>
    /// Crea y configura un HttpClient para consultar el servicio de catálogos
    /// </summary>
    private HttpClient CrearHttpClientCatalogos()
    {
        var catalogosBaseUrl = _configuration["CatalogosApi:BaseUrl"];
        if (string.IsNullOrWhiteSpace(catalogosBaseUrl))
        {
            throw new InvalidOperationException("La configuración 'CatalogosApi:BaseUrl' no está definida");
        }

        var httpClient = _httpClientFactory.CreateClient();
        httpClient.BaseAddress = new Uri(catalogosBaseUrl);
        httpClient.Timeout = TimeSpan.FromSeconds(30);
        return httpClient;
    }

    /// <summary>
    /// Extrae el array de planes de la respuesta JSON del servicio de catálogos
    /// </summary>
    private static JsonElement? ExtraerArrayPlanes(JsonElement planesResponse)
    {
        // Intentar estructura POST (data.planes)
        if (planesResponse.TryGetProperty("data", out var dataElement))
        {
            if (dataElement.TryGetProperty("planes", out var planesElement) && 
                planesElement.ValueKind == JsonValueKind.Array)
            {
                return planesElement;
            }
            // Intentar estructura GET (data es array directamente)
            if (dataElement.ValueKind == JsonValueKind.Array)
            {
                return dataElement;
            }
        }
        // También intentar con "datos" (versión en español)
        if (planesResponse.TryGetProperty("datos", out var datosElement))
        {
            if (datosElement.TryGetProperty("planes", out var planesElementDatos) && 
                planesElementDatos.ValueKind == JsonValueKind.Array)
            {
                return planesElementDatos;
            }
            if (datosElement.ValueKind == JsonValueKind.Array)
            {
                return datosElement;
            }
        }
        return null;
    }

    /// <summary>
    /// Busca un plan en un array de planes con precios y determina si es de tipo persona
    /// </summary>
    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnPlanesConPrecios(JsonElement? planesArray, int idPlan)
    {
        if (!planesArray.HasValue || planesArray.Value.ValueKind != JsonValueKind.Array)
        {
            return (false, null, null);
        }

        foreach (var plan in planesArray.Value.EnumerateArray())
        {
            // Buscar por "id" o "plan_id" según la estructura
            long? planId = null;
            if (plan.TryGetProperty("id", out var planIdElement))
            {
                planId = planIdElement.GetInt64();
            }
            else if (plan.TryGetProperty("plan_id", out var planIdElement2))
            {
                planId = planIdElement2.GetInt64();
            }

            if (planId.HasValue && planId.Value == idPlan)
            {
                string? nombrePlan = null;
                if (plan.TryGetProperty("nombrePlan", out var nombrePlanElement))
                {
                    nombrePlan = nombrePlanElement.GetString();
                }
                else if (plan.TryGetProperty("nombre", out var nombreElement))
                {
                    nombrePlan = nombreElement.GetString();
                }

                // Buscar plan_product_type_name en metadata o directamente
                if (plan.TryGetProperty("metadata", out var metadataElement))
                {
                    if (metadataElement.TryGetProperty("tipoProducto", out var tipoProductoElement))
                    {
                        var tipoProducto = tipoProductoElement.GetString();
                        var esPersona = tipoProducto?.Equals("PERSONA", StringComparison.OrdinalIgnoreCase) == true;
                        return (true, esPersona, nombrePlan);
                    }
                }

                // Buscar plan_product_type_name directamente en el plan
                if (plan.TryGetProperty("plan_product_type_name", out var planProductTypeElement))
                {
                    var planProductType = planProductTypeElement.GetString();
                    var esPersona = planProductType?.Equals("PERSONA", StringComparison.OrdinalIgnoreCase) == true;
                    return (true, esPersona, nombrePlan);
                }

                // Si no está en metadata, buscar directamente en el plan
                if (plan.TryGetProperty("tipoCliente", out var tipoClienteElement))
                {
                    var tipoCliente = tipoClienteElement.GetString();
                    var esPersona = tipoCliente?.Equals("NATURAL", StringComparison.OrdinalIgnoreCase) == true;
                    return (true, esPersona, nombrePlan);
                }

                // Si encontramos el plan pero no podemos determinar el tipo, retornar encontrado pero sin tipo
                return (true, null, nombrePlan);
            }
        }
        return (false, null, null);
    }

    /// <summary>
    /// Busca un plan en un array y determina si es de tipo persona
    /// </summary>
    private static bool? BuscarTipoPlanEnArray(JsonElement planesArray, int idPlan)
    {
        foreach (var plan in planesArray.EnumerateArray())
        {
            // Buscar por "id" o "plan_id" según la estructura
            long? planId = null;
            if (plan.TryGetProperty("id", out var planIdElement))
            {
                planId = planIdElement.GetInt64();
            }
            else if (plan.TryGetProperty("plan_id", out var planIdElement2))
            {
                planId = planIdElement2.GetInt64();
            }

            if (planId.HasValue && planId.Value == idPlan)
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

                // Buscar plan_product_type_name directamente en el plan
                if (plan.TryGetProperty("plan_product_type_name", out var planProductTypeElement))
                {
                    var planProductType = planProductTypeElement.GetString();
                    return planProductType?.Equals("PERSONA", StringComparison.OrdinalIgnoreCase) == true;
                }

                // Si no está en metadata, buscar directamente en el plan
                if (plan.TryGetProperty("tipoCliente", out var tipoClienteElement))
                {
                    var tipoCliente = tipoClienteElement.GetString();
                    return tipoCliente?.Equals("NATURAL", StringComparison.OrdinalIgnoreCase) == true;
                }
            }
        }
        return null;
    }

    /// <summary>
    /// Busca el plan en las variantes (contenido y estructura) y determina su tipo
    /// </summary>
    private (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnVariantes(
        JsonElement variantesElement, 
        int idPlan, 
        string? tipoProductoSuperior, 
        string? nombrePlanSuperior)
    {
        // Buscar en contenido.mensual y contenido.anual
        if (variantesElement.TryGetProperty("contenido", out var contenidoElement))
        {
            var resultado = BuscarPlanEnVariantesContenido(contenidoElement, idPlan, tipoProductoSuperior, nombrePlanSuperior);
            if (resultado.encontrado)
            {
                return resultado;
            }
        }
        
        // Buscar en estructura.mensual y estructura.anual
        if (variantesElement.TryGetProperty("estructura", out var estructuraElement))
        {
            var resultado = BuscarPlanEnVariantesContenido(estructuraElement, idPlan, tipoProductoSuperior, nombrePlanSuperior);
            if (resultado.encontrado)
            {
                return resultado;
            }
        }
        
        return (false, null, null);
    }

    /// <summary>
    /// Busca el plan en las variantes mensual y anual de un elemento contenido/estructura
    /// </summary>
    private (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnVariantesContenido(
        JsonElement contenidoElement, 
        int idPlan, 
        string? tipoProductoSuperior, 
        string? nombrePlanSuperior)
    {
        if (contenidoElement.TryGetProperty("mensual", out var mensualElement))
        {
            if (BuscarPlanEnVariante(mensualElement, idPlan))
            {
                var nombrePlan = mensualElement.TryGetProperty("nombrePlan", out var nombreVariante) 
                    ? nombreVariante.GetString() 
                    : nombrePlanSuperior;
                return (true, tipoProductoSuperior?.Equals("PERSONA", StringComparison.OrdinalIgnoreCase) == true, nombrePlan);
            }
        }
        
        if (contenidoElement.TryGetProperty("anual", out var anualElement))
        {
            if (BuscarPlanEnVariante(anualElement, idPlan))
            {
                var nombrePlan = anualElement.TryGetProperty("nombrePlan", out var nombreVariante) 
                    ? nombreVariante.GetString() 
                    : nombrePlanSuperior;
                return (true, tipoProductoSuperior?.Equals("PERSONA", StringComparison.OrdinalIgnoreCase) == true, nombrePlan);
            }
        }
        
        return (false, null, null);
    }

    /// <summary>
    /// Extrae los valores de código, nombre e ID de una provincia desde JsonElement
    /// </summary>
    private static (string? code, string? name, int? id) ExtraerValoresProvincia(JsonElement provincia)
    {
        var code = provincia.TryGetProperty("code", out var codeElement) ? codeElement.GetString() : null;
        var name = provincia.TryGetProperty("name", out var nameElement) ? nameElement.GetString() : null;
        var id = provincia.TryGetProperty("id", out var idElement) ? idElement.GetInt32() : (int?)null;
        return (code, name, id);
    }

    /// <summary>
    /// Busca una provincia por código y retorna su ID si se encuentra
    /// </summary>
    private int? BuscarProvinciaPorCodigo(string? codeValue, string codigoNormalizado, string codigoProvincia, int? idValue)
    {
        if (string.IsNullOrWhiteSpace(codeValue) || !idValue.HasValue)
        {
            return null;
        }

        var codeNormalizado = codeValue.Trim().ToUpperInvariant();
        if (codeNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            _loggerEventGrid.Warning(
                $"Provincia encontrada por código: '{codigoProvincia}' -> id: {idValue}",
                new Dictionary<string, string>
                {
                    { CodigoProvincia, codigoProvincia },
                    { IdAffinity, idValue.Value.ToString() },
                    { "CodeEncontrado", codeValue },
                    { "CodeNormalizado", codeNormalizado },
                    { "CodigoBuscadoNormalizado", codigoNormalizado }
                });
            return idValue.Value;
        }
        
        // Log detallado para debugging cuando no coincide
        if (codigoNormalizado == "PIC" || codeNormalizado.Contains("PIC", StringComparison.OrdinalIgnoreCase))
        {
            _loggerEventGrid.Warning(
                $"Comparación de código no coincidió: buscado='{codigoNormalizado}' vs encontrado='{codeNormalizado}'",
                new Dictionary<string, string>
                {
                    { "CodigoBuscado", codigoProvincia },
                    { "CodigoBuscadoNormalizado", codigoNormalizado },
                    { "CodeEncontrado", codeValue },
                    { "CodeNormalizado", codeNormalizado },
                    { "IdProvincia", idValue?.ToString() ?? "null" }
                });
        }
        
        return null;
    }

    /// <summary>
    /// Busca una provincia por nombre y retorna su ID si se encuentra
    /// </summary>
    private int? BuscarProvinciaPorNombre(string? nameValue, string codigoNormalizado, string codigoProvincia, int? idValue)
    {
        if (string.IsNullOrWhiteSpace(nameValue) || !idValue.HasValue)
        {
            return null;
        }

        var nameNormalizado = nameValue.Trim().ToUpperInvariant();
        if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            _loggerEventGrid.Warning(
                $"Provincia encontrada por nombre: '{codigoProvincia}' -> id: {idValue}",
                new Dictionary<string, string>
                {
                    { CodigoProvincia, codigoProvincia },
                    { IdAffinity, idValue.Value.ToString() },
                    { "NameEncontrado", nameValue }
                });
            return idValue.Value;
        }
        
        return null;
    }


    /// <summary>
    /// Busca una ciudad por código y retorna su ID si se encuentra
    /// </summary>
    private int? BuscarCiudadPorCodigo(string? codeValue, string codigoNormalizado, string codigoCiudad, int provinciaIdAffinity, int? idValue)
    {
        if (string.IsNullOrWhiteSpace(codeValue) || !idValue.HasValue)
        {
            return null;
        }

        var codeNormalizado = codeValue.Trim().ToUpperInvariant();
        if (codeNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            _loggerEventGrid.Warning(
                $"Ciudad encontrada por código: '{codigoCiudad}' -> id: {idValue}",
                new Dictionary<string, string>
                {
                    { CodigoCiudad, codigoCiudad },
                    { IdAffinity, idValue.Value.ToString() },
                    { "CodeEncontrado", codeValue },
                    { ProvinciaIdAffinity, provinciaIdAffinity.ToString() }
                });
            return idValue.Value;
        }
        
        return null;
    }

    /// <summary>
    /// Busca una ciudad por nombre y retorna su ID si se encuentra
    /// </summary>
    private int? BuscarCiudadPorNombre(string? nameValue, string codigoNormalizado, string codigoCiudad, int provinciaIdAffinity, int? idValue)
    {
        if (string.IsNullOrWhiteSpace(nameValue) || !idValue.HasValue)
        {
            return null;
        }

        var nameNormalizado = nameValue.Trim().ToUpperInvariant();
        if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            _loggerEventGrid.Warning(
                $"Ciudad encontrada por nombre: '{codigoCiudad}' -> id: {idValue}",
                new Dictionary<string, string>
                {
                    { CodigoCiudad, codigoCiudad },
                    { IdAffinity, idValue.Value.ToString() },
                    { "NameEncontrado", nameValue },
                    { ProvinciaIdAffinity, provinciaIdAffinity.ToString() }
                });
            return idValue.Value;
        }
        
        return null;
    }


    /// <summary>
    /// Determina si el plan es de tipo "persona" o "bienes" consultando el catálogo de planes (método legacy, usado como fallback)
    /// </summary>
    private async Task<bool> DeterminarTipoPlanAsync(
        long idSponsor,
        int idProducto,
        int idPlan,
        CancellationToken cancellationToken)
    {
        try
        {
            var httpClient = CrearHttpClientCatalogos();

            // Primero intentar POST con filtro por productos
            var requestBody = new
            {
                idSponsor = idSponsor,
                idProductos = new[] { (long)idProducto }
            };

            var jsonBody = JsonSerializer.Serialize(requestBody);
            var content = new StringContent(jsonBody, Encoding.UTF8, "application/json");

            var response = await httpClient.PostAsync("/api/catalogos/v1/catalogo/planes", content, cancellationToken);
            string responseContent = string.Empty;
            bool usarGetSinFiltro = false;

            if (!response.IsSuccessStatusCode)
            {
                var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
                
                // Si el error es 500 con "No se encontraron resultados", marcar para usar GET sin filtro
                if (response.StatusCode == System.Net.HttpStatusCode.InternalServerError && 
                    errorContent.Contains("No se encontraron resultados", StringComparison.OrdinalIgnoreCase))
                {
                    _loggerEventGrid.Warning(
                        "No se encontraron resultados con filtro de productos, intentando GET sin filtro",
                        new Dictionary<string, string>
                        {
                            { IdSponsor, idSponsor.ToString() },
                            { IdProducto, idProducto.ToString() },
                            { IdPlan, idPlan.ToString() }
                        });
                    usarGetSinFiltro = true;
                }
                else
                {
                    // Para otros errores, lanzar excepción normalmente
                    _loggerEventGrid.Error(
                        $"El servicio de catálogos retornó un error HTTP {(int)response.StatusCode}",
                        null,
                        new Dictionary<string, string>
                        {
                            { StatusCode, ((int)response.StatusCode).ToString() },
                            { "ErrorContent", errorContent },
                            { IdSponsor, idSponsor.ToString() },
                            { IdProducto, idProducto.ToString() },
                            { IdPlan, idPlan.ToString() }
                        });
                    throw new InvalidOperationException(
                        $"Error al consultar catálogo de planes: HTTP {(int)response.StatusCode}. " +
                        $"El servicio de catálogos puede no estar disponible o estar experimentando problemas. " +
                        $"Verifique que el servicio 'saludsa-catalogos-api' esté ejecutándose correctamente. " +
                        $"Detalles: {errorContent}");
                }
            }
            else
            {
                responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            }

            // Si necesitamos usar GET sin filtro (porque el POST falló con "No se encontraron resultados")
            if (usarGetSinFiltro)
            {
                var getResponse = await httpClient.GetAsync($"/api/catalogos/v1/catalogo/planes?idSponsor={idSponsor}", cancellationToken);
                
                if (!getResponse.IsSuccessStatusCode)
                {
                    var getErrorContent = await getResponse.Content.ReadAsStringAsync(cancellationToken);
                    _loggerEventGrid.Error(
                        $"El servicio de catálogos retornó un error HTTP {(int)getResponse.StatusCode} en GET sin filtro",
                        null,
                        new Dictionary<string, string>
                        {
                            { "StatusCode", ((int)getResponse.StatusCode).ToString() },
                            { "ErrorContent", getErrorContent },
                            { IdSponsor, idSponsor.ToString() },
                            { IdProducto, idProducto.ToString() },
                            { IdPlan, idPlan.ToString() }
                        });
                    throw new InvalidOperationException(
                        $"Error al consultar catálogo de planes: HTTP {(int)getResponse.StatusCode}. " +
                        $"El servicio de catálogos puede no estar disponible o estar experimentando problemas. " +
                        $"Verifique que el servicio 'saludsa-catalogos-api' esté ejecutándose correctamente. " +
                        $"Detalles: {getErrorContent}");
                }
                
                responseContent = await getResponse.Content.ReadAsStringAsync(cancellationToken);
            }

            // Validar que el contenido no esté vacío antes de deserializar
            if (string.IsNullOrWhiteSpace(responseContent))
            {
                _loggerEventGrid.Error(
                    "El servicio de catálogos retornó una respuesta vacía",
                    null,
                    new Dictionary<string, string>
                    {
                        { IdSponsor, idSponsor.ToString() },
                        { IdProducto, idProducto.ToString() },
                        { IdPlan, idPlan.ToString() }
                    });
                throw new InvalidOperationException(
                    "El servicio de catálogos retornó una respuesta vacía. " +
                    "Verifique que el servicio 'saludsa-catalogos-api' esté funcionando correctamente.");
            }

            JsonElement planesResponse;
            try
            {
                planesResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
            }
            catch (JsonException jsonEx)
            {
                _loggerEventGrid.Error(
                    "Error al deserializar respuesta JSON del catálogo de planes",
                    jsonEx,
                    new Dictionary<string, string>
                    {
                        { IdSponsor, idSponsor.ToString() },
                        { IdProducto, idProducto.ToString() },
                        { IdPlan, idPlan.ToString() },
                        { "ResponseContent", responseContent.Length > 500 ? string.Concat(responseContent.AsSpan(0, 500), "...") : responseContent }
                    });
                throw new InvalidOperationException(
                    $"Error al deserializar respuesta del catálogo de planes. " +
                    $"El servicio de catálogos puede estar retornando un formato JSON inválido. " +
                    $"Verifique que el servicio 'saludsa-catalogos-api' esté funcionando correctamente. " +
                    $"Error: {jsonEx.Message}");
            }

            // Buscar el plan específico por idPlan
            var planesArray = ExtraerArrayPlanes(planesResponse);
            var esPersonaEncontrado = planesArray.HasValue ? BuscarTipoPlanEnArray(planesArray.Value, idPlan) : null;

            // Si el POST fue exitoso pero no encontramos el plan, intentar GET sin filtro
            if (!usarGetSinFiltro && !esPersonaEncontrado.HasValue && response.IsSuccessStatusCode)
            {
                _loggerEventGrid.Warning(
                    "Plan no encontrado en respuesta filtrada por productos, intentando GET sin filtro",
                    new Dictionary<string, string>
                    {
                        { IdSponsor, idSponsor.ToString() },
                        { IdProducto, idProducto.ToString() },
                        { IdPlan, idPlan.ToString() }
                    });
                
                var getResponse = await httpClient.GetAsync($"/api/catalogos/v1/catalogo/planes?idSponsor={idSponsor}", cancellationToken);
                
                if (getResponse.IsSuccessStatusCode)
                {
                    responseContent = await getResponse.Content.ReadAsStringAsync(cancellationToken);
                    
                    // Re-deserializar la respuesta del GET
                    planesResponse = JsonSerializer.Deserialize<JsonElement>(responseContent);
                    
                    // Re-buscar el plan en la nueva respuesta
                    planesArray = ExtraerArrayPlanes(planesResponse);
                    esPersonaEncontrado = planesArray.HasValue ? BuscarTipoPlanEnArray(planesArray.Value, idPlan) : null;
                }
            }

            // Si encontramos el plan y determinamos su tipo, retornar el resultado
            if (esPersonaEncontrado.HasValue)
            {
                return esPersonaEncontrado.Value;
            }

            // Por defecto, asumir que es persona si no se puede determinar
            _loggerEventGrid.Warning(
                "No se pudo determinar el tipo de plan, se asume PERSONA por defecto",
                new Dictionary<string, string>
                {
                            { IdSponsor, idSponsor.ToString() },
                    { "IdProducto", idProducto.ToString() },
                    { "IdPlan", idPlan.ToString() }
                });
            return true;
        }
        catch (HttpRequestException httpEx)
        {
            _loggerEventGrid.Error(
                "El servicio de catálogos no está disponible (HTTP error). No se puede determinar tipo de plan, se asume PERSONA por defecto",
                httpEx,
                new Dictionary<string, string>
                {
                            { IdSponsor, idSponsor.ToString() },
                    { "IdProducto", idProducto.ToString() },
                    { IdPlan, idPlan.ToString() },
                    { "HttpError", httpEx.Message }
                });
            // Por defecto, asumir que es persona
            return true;
        }
        catch (TaskCanceledException timeoutEx) when (timeoutEx.InnerException is TimeoutException)
        {
            _loggerEventGrid.Error(
                "Timeout al consultar servicio de catálogos. No se puede determinar tipo de plan, se asume PERSONA por defecto",
                timeoutEx,
                new Dictionary<string, string>
                {
                            { IdSponsor, idSponsor.ToString() },
                    { "IdProducto", idProducto.ToString() },
                    { "IdPlan", idPlan.ToString() }
                });
            // Por defecto, asumir que es persona
            return true;
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta JSON del catálogo de planes. No se puede determinar tipo de plan, se asume PERSONA por defecto",
                jsonEx,
                new Dictionary<string, string>
                {
                            { IdSponsor, idSponsor.ToString() },
                    { "IdProducto", idProducto.ToString() },
                    { "IdPlan", idPlan.ToString() }
                });
            // Por defecto, asumir que es persona
            return true;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al determinar tipo de plan",
                ex,
                new Dictionary<string, string>
                {
                            { IdSponsor, idSponsor.ToString() },
                    { "IdProducto", idProducto.ToString() },
                    { "IdPlan", idPlan.ToString() }
                });
            // Por defecto, asumir que es persona
            return true;
        }
    }

    /// <summary>
    /// Convierte un código de catálogo de provincia a ID de Affinity
    /// Busca en el catálogo de Affinity usando el código (code) o nombre (name) y retorna el id numérico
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
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                _loggerEventGrid.Warning(
                    "No se pudo obtener provincias desde el catálogo de Affinity",
                    new Dictionary<string, string>
                    {
                        { CodigoProvincia, codigoProvincia },
                        { "Exito", respuesta.Exito.ToString() },
                        { "DatosEsNull", (respuesta.Datos == null).ToString() },
                        { "CantidadDatos", respuesta.Datos?.Count.ToString() ?? "0" }
                    });
                return null;
            }

            var codigoNormalizado = codigoProvincia.Trim().ToUpperInvariant();
            var provinciasEncontradas = new List<string>();

            _loggerEventGrid.Info(
                $"Iniciando búsqueda de provincia en catálogo: código recibido = '{codigoProvincia}', normalizado = '{codigoNormalizado}', total provincias = {respuesta.Datos.Count}",
                new Dictionary<string, string>
                {
                    { CodigoProvincia, codigoProvincia },
                    { "CodigoNormalizado", codigoNormalizado },
                    { "TotalProvincias", respuesta.Datos.Count.ToString() }
                });

            // Iterar sobre la lista de provincias
            // El campo 'id' que viene del catálogo ES el IdAffinity que necesitamos
            // Nota: El JSON puede venir con 'id' como long, pero Affinity espera int en los requests
            foreach (var provincia in respuesta.Datos)
            {
                var codeValue = provincia.Code;
                var nameValue = provincia.Name;
                var idAffinityLong = provincia.Id; // El id del catálogo ES el IdAffinity (puede venir como long)
                
                // Convertir long a int (los IDs de Affinity normalmente caben en int)
                if (idAffinityLong > int.MaxValue || idAffinityLong < int.MinValue)
                {
                    _loggerEventGrid.Warning(
                        $"IdAffinity fuera del rango de int: {idAffinityLong}",
                        new Dictionary<string, string>
                        {
                            { CodigoProvincia, codigoProvincia },
                            { "IdAffinityLong", idAffinityLong.ToString() }
                        });
                    continue;
                }
                
                var idAffinity = (int)idAffinityLong;
                
                // Guardar para logging
                if (!string.IsNullOrWhiteSpace(codeValue) || !string.IsNullOrWhiteSpace(nameValue))
                {
                    provinciasEncontradas.Add($"id:{idAffinity} code:{codeValue} name:{nameValue}");
                }

                // Buscar por código (code) - comparación directa
                if (!string.IsNullOrWhiteSpace(codeValue))
                {
                    var codeNormalizadoEncontrado = codeValue.Trim().ToUpperInvariant();
                    if (codeNormalizadoEncontrado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
                    {
                        _loggerEventGrid.Info(
                            $"Provincia encontrada por código: '{codigoProvincia}' -> IdAffinity: {idAffinity}",
                            new Dictionary<string, string>
                            {
                                { CodigoProvincia, codigoProvincia },
                                { IdAffinity, idAffinity.ToString() },
                                { "CodeEncontrado", codeValue }
                            });
                        return idAffinity; // El id del catálogo ES el IdAffinity
                    }
                }

                // Buscar por nombre (name) si no se encontró por código
                if (!string.IsNullOrWhiteSpace(nameValue))
                {
                    var nameNormalizado = nameValue.Trim().ToUpperInvariant();
                    if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                        nameNormalizado.Contains(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
                        codigoNormalizado.Contains(nameNormalizado, StringComparison.OrdinalIgnoreCase))
                    {
                        _loggerEventGrid.Info(
                            $"Provincia encontrada por nombre: '{codigoProvincia}' -> IdAffinity: {idAffinity}",
                            new Dictionary<string, string>
                            {
                                { CodigoProvincia, codigoProvincia },
                                { IdAffinity, idAffinity.ToString() },
                                { "NameEncontrado", nameValue }
                            });
                        return idAffinity; // El id del catálogo ES el IdAffinity
                    }
                }
            }

            // Si no se encontró, loggear todas las provincias disponibles para debugging
            _loggerEventGrid.Warning(
                $"No se encontró provincia '{codigoProvincia}' en el catálogo de Affinity",
                new Dictionary<string, string>
                {
                    { CodigoProvincia, codigoProvincia },
                    { "ProvinciasDisponibles", string.Join("; ", provinciasEncontradas.Take(10)) },
                    { "TotalProvincias", provinciasEncontradas.Count.ToString() }
                });

            return null;
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            _loggerEventGrid.Warning(
                "El servicio de catálogos no está disponible (gRPC Unavailable)",
                new Dictionary<string, string>
                {
                    { CodigoProvincia, codigoProvincia },
                    { StatusCode, rpcEx.StatusCode.ToString() },
                    { StatusDetail, rpcEx.Status.Detail ?? string.Empty }
                });
            return null;
        }
        catch (JsonException)
        {
            _loggerEventGrid.Warning(
                "Error al deserializar respuesta JSON del catálogo de provincias",
                new Dictionary<string, string> { { CodigoProvincia, codigoProvincia } });
            return null;
        }
        catch (Exception)
        {
            _loggerEventGrid.Warning(
                "Error al convertir código de provincia a ID de Affinity",
                new Dictionary<string, string> { { CodigoProvincia, codigoProvincia } });
            return null;
        }
    }

    /// <summary>
    /// Convierte un código de catálogo de ciudad a ID de Affinity
    /// Busca por código (code) o nombre (name) para mayor flexibilidad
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
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerCiudadesAsync<AffinityDtos.CiudadDto>(provinciaIdAffinity, cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                _loggerEventGrid.Warning(
                    "No se pudo obtener ciudades desde el catálogo de Affinity",
                    new Dictionary<string, string>
                    {
                        { CodigoCiudad, codigoCiudad },
                        { ProvinciaIdAffinity, provinciaIdAffinity.ToString() },
                        { "Exito", respuesta.Exito.ToString() },
                        { "DatosEsNull", (respuesta.Datos == null).ToString() },
                        { "CantidadDatos", respuesta.Datos?.Count.ToString() ?? "0" }
                    });
                return null;
            }

            var codigoNormalizado = codigoCiudad.Trim().ToUpperInvariant();
            var ciudadesEncontradas = new List<string>();

            _loggerEventGrid.Warning(
                $"Iniciando búsqueda de ciudad en catálogo: código recibido = '{codigoCiudad}', normalizado = '{codigoNormalizado}', provinciaId = {provinciaIdAffinity}, total ciudades = {respuesta.Datos.Count}",
                new Dictionary<string, string>
                {
                    { CodigoCiudad, codigoCiudad },
                    { "CodigoNormalizado", codigoNormalizado },
                    { ProvinciaIdAffinity, provinciaIdAffinity.ToString() },
                    { "TotalCiudades", respuesta.Datos.Count.ToString() }
                });

            // Buscar por código o nombre
            // Nota: El JSON puede venir con 'id' como long, pero Affinity espera int en los requests
            foreach (var ciudad in respuesta.Datos)
            {
                var codeValue = ciudad.Code;
                var nameValue = ciudad.Name;
                var idCiudadLong = ciudad.Id; // El id del catálogo ES el IdAffinity (puede venir como long)
                
                // Convertir long a int (los IDs de Affinity normalmente caben en int)
                if (idCiudadLong > int.MaxValue || idCiudadLong < int.MinValue)
                {
                    _loggerEventGrid.Warning(
                        $"IdAffinity de ciudad fuera del rango de int: {idCiudadLong}",
                        new Dictionary<string, string>
                        {
                            { CodigoCiudad, codigoCiudad },
                            { "IdCiudadLong", idCiudadLong.ToString() }
                        });
                    continue;
                }
                
                var idValue = (int)idCiudadLong;
                
                // Guardar para logging
                if (!string.IsNullOrWhiteSpace(codeValue) || !string.IsNullOrWhiteSpace(nameValue))
                {
                    ciudadesEncontradas.Add($"id:{idValue} code:{codeValue} name:{nameValue}");
                }

                // Buscar por código (code)
                var resultadoPorCodigo = BuscarCiudadPorCodigo(codeValue, codigoNormalizado, codigoCiudad, provinciaIdAffinity, idValue);
                if (resultadoPorCodigo.HasValue)
                {
                    return resultadoPorCodigo.Value;
                }

                // Buscar por nombre (name) si no se encontró por código
                var resultadoPorNombre = BuscarCiudadPorNombre(nameValue, codigoNormalizado, codigoCiudad, provinciaIdAffinity, idValue);
                if (resultadoPorNombre.HasValue)
                {
                    return resultadoPorNombre.Value;
                }
            }

            // Si no se encontró, loggear todas las ciudades disponibles para debugging
            _loggerEventGrid.Warning(
                $"No se encontró ciudad '{codigoCiudad}' en el catálogo de Affinity para provincia {provinciaIdAffinity}",
                new Dictionary<string, string>
                {
                    { CodigoCiudad, codigoCiudad },
                    { ProvinciaIdAffinity, provinciaIdAffinity.ToString() },
                    { "CiudadesDisponibles", string.Join("; ", ciudadesEncontradas.Take(10)) },
                    { "TotalCiudades", ciudadesEncontradas.Count.ToString() }
                });

            return null;
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            _loggerEventGrid.Warning(
                "El servicio de catálogos no está disponible (gRPC Unavailable)",
                new Dictionary<string, string>
                {
                    { CodigoCiudad, codigoCiudad },
                    { ProvinciaIdAffinity, provinciaIdAffinity.ToString() },
                    { StatusCode, rpcEx.StatusCode.ToString() },
                    { StatusDetail, rpcEx.Status.Detail ?? string.Empty }
                });
            return null;
        }
        catch (JsonException)
        {
            _loggerEventGrid.Warning(
                "Error al deserializar respuesta JSON del catálogo de ciudades",
                new Dictionary<string, string>
                {
                    { CodigoCiudad, codigoCiudad },
                    { ProvinciaIdAffinity, provinciaIdAffinity.ToString() }
                });
            return null;
        }
        catch (Exception)
        {
            _loggerEventGrid.Warning(
                "Error al convertir código de ciudad a ID de Affinity",
                new Dictionary<string, string>
                {
                    { CodigoCiudad, codigoCiudad },
                    { ProvinciaIdAffinity, provinciaIdAffinity.ToString() }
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
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerGenerosAsync<AffinityDtos.GeneroDto>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                _loggerEventGrid.Warning(
                    "No se pudo obtener géneros desde el catálogo de Affinity",
                    new Dictionary<string, string>
                    {
                        { "CodigoGenero", codigoGenero },
                        { "Exito", respuesta.Exito.ToString() },
                        { "DatosEsNull", (respuesta.Datos == null).ToString() },
                        { "CantidadDatos", respuesta.Datos?.Count.ToString() ?? "0" }
                    });
                return null;
            }

            var codigoNormalizado = codigoGenero.Trim().ToUpperInvariant();

            _loggerEventGrid.Info(
                $"Iniciando búsqueda de género en catálogo: código recibido = '{codigoGenero}', normalizado = '{codigoNormalizado}', total géneros = {respuesta.Datos.Count}",
                new Dictionary<string, string>
                {
                    { "CodigoGenero", codigoGenero },
                    { "CodigoNormalizado", codigoNormalizado },
                    { "TotalGeneros", respuesta.Datos.Count.ToString() }
                });

            // Iterar sobre la lista de géneros
            // El campo 'id' que viene del catálogo ES el IdAffinity que necesitamos
            // Nota: El JSON puede venir con 'id' como long o double, pero Affinity espera int en los requests
            foreach (var genero in respuesta.Datos)
            {
                var codeValue = genero.Code;
                var nameValue = genero.Name;
                var idAffinityLong = genero.Id; // El id del catálogo ES el IdAffinity (puede venir como long o double)

                // Convertir long a int (los IDs de Affinity normalmente caben en int)
                if (idAffinityLong > int.MaxValue || idAffinityLong < int.MinValue)
                {
                    _loggerEventGrid.Warning(
                        $"IdAffinity fuera del rango de int: {idAffinityLong}",
                        new Dictionary<string, string>
                        {
                            { "CodigoGenero", codigoGenero },
                            { "IdAffinityLong", idAffinityLong.ToString() }
                        });
                    continue;
                }

                var idAffinity = (int)idAffinityLong;

                // Buscar por código (code) - comparación directa
                if (!string.IsNullOrWhiteSpace(codeValue))
                {
                    var codeNormalizadoEncontrado = codeValue.Trim().ToUpperInvariant();
                    if (codeNormalizadoEncontrado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
                    {
                        _loggerEventGrid.Info(
                            $"Género encontrado por código: '{codigoGenero}' -> IdAffinity: {idAffinity}",
                            new Dictionary<string, string>
                            {
                                { "CodigoGenero", codigoGenero },
                                { IdAffinity, idAffinity.ToString() },
                                { "CodeEncontrado", codeValue }
                            });
                        return idAffinity; // El id del catálogo ES el IdAffinity
                    }
                }

                // Buscar por nombre (name) si no se encontró por código
                if (!string.IsNullOrWhiteSpace(nameValue))
                {
                    var nameNormalizado = nameValue.Trim().ToUpperInvariant();
                    if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
                    {
                        _loggerEventGrid.Info(
                            $"Género encontrado por nombre: '{codigoGenero}' -> IdAffinity: {idAffinity}",
                            new Dictionary<string, string>
                            {
                                { "CodigoGenero", codigoGenero },
                                { IdAffinity, idAffinity.ToString() },
                                { "NameEncontrado", nameValue }
                            });
                        return idAffinity; // El id del catálogo ES el IdAffinity
                    }
                }
            }

            _loggerEventGrid.Warning(
                $"No se encontró género con código/nombre '{codigoGenero}' en el catálogo",
                new Dictionary<string, string>
                {
                    { "CodigoGenero", codigoGenero },
                    { "CodigoNormalizado", codigoNormalizado },
                    { "TotalGeneros", respuesta.Datos.Count.ToString() }
                });

            return null;
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            _loggerEventGrid.Warning(
                "El servicio de catálogos no está disponible (gRPC Unavailable)",
                new Dictionary<string, string>
                {
                    { "CodigoGenero", codigoGenero },
                    { StatusCode, rpcEx.StatusCode.ToString() },
                    { StatusDetail, rpcEx.Status.Detail ?? string.Empty }
                });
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
        // PENDIENTE: Implementar cuando esté disponible el método gRPC para obtener usuario por ID con IdAffinity.
        // Actualmente el servicio de usuarios no expone este método, por lo que se retorna null y se usará un valor por defecto (227).
        // Issue relacionado: Requiere actualización del proto de usuarios para incluir IdAffinity en la respuesta.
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
    private static Task<int?> ObtenerIdAffinityZonaAsync()
    {
        // PENDIENTE: Implementar cuando el proto de ZonaRespuestaGrpc incluya IdAffinity.
        // Actualmente el proto no expone este campo, por lo que se retorna null (el campo zonificacionId es opcional en el request).
        // Issue relacionado: Requiere actualización del proto de usuarios para incluir IdAffinity en ZonaRespuestaGrpc.
        return Task.FromResult<int?>(null);
    }

    /// <summary>
    /// Obtiene el email del cliente desde la tabla Clientes.Contactos usando IdClientes
    /// </summary>
    private async Task<string?> ObtenerEmailDesdeContactosAsync(
        Guid idClientes,
        CancellationToken cancellationToken)
    {
        try
        {
            var filtros = new ConsultarContactosFiltros();
            var contactos = await _repositorios.ContactoRepositorio.ConsultarTodosAsync(
                idClientes,
                filtros,
                cancellationToken);

            // Buscar el primer contacto activo con email válido
            var contactoConEmail = contactos
                .Where(c => c.Activo && !string.IsNullOrWhiteSpace(c.Correo))
                .FirstOrDefault();

            if (contactoConEmail != null)
            {
                return contactoConEmail.Correo;
            }

            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener email desde Contactos",
                ex,
                new Dictionary<string, string> { { "IdClientes", idClientes.ToString() } });
            return null;
        }
    }

    /// <summary>
    /// Normaliza el código de provincia que viene de la base de datos
    /// Convierte "NO_APLICA" o valores vacíos a código válido para buscar en Affinity (PIC por defecto)
    /// El método de conversión buscará en el catálogo de Affinity por código (code) o nombre (name) y retornará el id numérico
    /// </summary>
    private static string NormalizarCodigoProvincia(string? idCatProvincia)
    {
        if (string.IsNullOrWhiteSpace(idCatProvincia))
        {
            return "PIC"; // Valor por defecto: código de Pichincha (id: 19 en Affinity, code: "PIC")
        }

        var codigoNormalizado = idCatProvincia.Trim().ToUpperInvariant();

        // Si es "NO_APLICA", usar valor por defecto
        if (codigoNormalizado == "NO_APLICA")
        {
            return "PIC"; // Valor por defecto: código de Pichincha (id: 19, code: "PIC")
        }

        // Si viene como "PICH", convertir a código corto "PIC" que es el que está en el catálogo
        if (codigoNormalizado == "PICH")
        {
            return "PIC";
        }

        // Si viene como nombre completo "PICHINCHA", convertir a código corto "PIC"
        if (codigoNormalizado == "PICHINCHA")
        {
            return "PIC";
        }

        // Si ya viene como código válido (PIC, etc.) o es numérico, retornar tal cual
        // El método de conversión buscará por código (code) o nombre (name) en el catálogo de Affinity
        // y retornará el id numérico correspondiente
        return codigoNormalizado;
    }

    /// <summary>
    /// Normaliza el código de género que viene de la base de datos
    /// Convierte GUIDs, códigos de una letra (M/F) o valores vacíos a códigos válidos para Affinity
    /// </summary>
    private static string NormalizarCodigoGenero(string? idCatGenero)
    {
        if (string.IsNullOrWhiteSpace(idCatGenero))
        {
            return "MASCULINO"; // Valor por defecto
        }

        var codigoNormalizado = idCatGenero.Trim().ToUpperInvariant();

        // Si es un código de una letra, convertir a nombre completo
        if (codigoNormalizado == "M")
        {
            return "MASCULINO";
        }
        
        if (codigoNormalizado == "F")
        {
            return "FEMENINO";
        }

        // Si ya viene como "MASCULINO" o "FEMENINO", retornar tal cual
        if (codigoNormalizado == "MASCULINO" || codigoNormalizado == "FEMENINO")
        {
            return codigoNormalizado;
        }

        // Si es un GUID, no podemos convertirlo directamente sin consultar el catálogo interno
        // Por ahora, usar valor por defecto y registrar un warning
        if (Guid.TryParse(codigoNormalizado, out _))
        {
            // Es un GUID, usar valor por defecto
            // PENDIENTE: Consultar catálogo interno para convertir GUID a código de Affinity.
            // Actualmente no hay un método disponible para esta conversión, por lo que se usa "MASCULINO" como valor por defecto.
            // Issue relacionado: Requiere implementación de método de conversión GUID -> código Affinity en el servicio de catálogos.
            return "MASCULINO"; // Valor por defecto cuando viene como GUID
        }

        // Si no coincide con ningún patrón conocido, usar valor por defecto
        return "MASCULINO";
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
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerTiposCuentaAsync<JsonElement>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null)
            {
                _loggerEventGrid.Warning(
                    "No se pudo obtener tipos de cuenta desde el catálogo de Affinity",
                    new Dictionary<string, string> { { "CodigoTipoCuenta", codigoTipoCuenta ?? string.Empty } });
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

            _loggerEventGrid.Warning(
                $"Tipo de cuenta '{codigoTipoCuenta}' no encontrado en catálogo",
                new Dictionary<string, string> { { "CodigoTipoCuenta", codigoTipoCuenta ?? string.Empty } });
            
            return null;
        }
        catch (Exception)
        {
            _loggerEventGrid.Warning(
                "Error al convertir código de tipo de cuenta a ID de Affinity",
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
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerTiposIdentificacionAsync<JsonElement>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null)
            {
                _loggerEventGrid.Warning(
                    "No se pudo obtener tipos de identificación desde el catálogo de Affinity",
                    new Dictionary<string, string> { { "CodigoTipoIdentificacion", codigoTipoIdentificacion ?? string.Empty } });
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

            _loggerEventGrid.Warning(
                $"Tipo de identificación '{codigoTipoIdentificacion}' no encontrado en catálogo",
                new Dictionary<string, string> { { "CodigoTipoIdentificacion", codigoTipoIdentificacion ?? string.Empty } });
            
            return null;
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            _loggerEventGrid.Warning(
                "El servicio de catálogos no está disponible (gRPC Unavailable)",
                new Dictionary<string, string>
                {
                    { "CodigoTipoIdentificacion", codigoTipoIdentificacion ?? string.Empty },
                    { StatusCode, rpcEx.StatusCode.ToString() },
                    { StatusDetail, rpcEx.Status.Detail ?? string.Empty }
                });
            return null;
        }
        catch (JsonException)
        {
            _loggerEventGrid.Warning(
                "Error al deserializar respuesta JSON del catálogo de tipos de identificación",
                new Dictionary<string, string> { { "CodigoTipoIdentificacion", codigoTipoIdentificacion ?? string.Empty } });
            return null;
        }
        catch (Exception)
        {
            _loggerEventGrid.Warning(
                "Error al obtener código de identificación desde catálogo de Affinity",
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
            var intervinienteTitular = await ObtenerIntervinienteTitularAsync(
                intervinienteFacturacion, clienteTitular, cancellationToken);
            
            var (codigoProvincia, codigoCiudad) = await PrepararDatosUbicacionAsync(
                intervinienteTitular, venta, cancellationToken);
            
            var codigoGenero = PrepararDatosGenero(clienteTitular, venta);
            
            var (provinciaIdAffinity, ciudadIdAffinity, generoIdAffinity) = await ConvertirCodigosAIdsAffinityAsync(
                codigoProvincia, codigoCiudad, codigoGenero, cancellationToken);
            
            var (vendedorIdAffinity, zonificacionIdAffinity) = await ObtenerIdsVendedorYZonaAsync(
                venta, cancellationToken);
            
            var (telefono, tipoTelefonoAcronimo, email) = await PrepararDatosContactoAsync(
                intervinienteTitular, intervinienteFacturacion, venta, cancellationToken);
            
            var (tipoCuenta, numeroCuenta, tipoCuentaIdAffinity) = await PrepararDatosMetodoPagoAsync(
                metodoPagoActivo, cancellationToken);
            
            ValidarDatosRequeridosPersona(intervinienteTitular, datosTitular, numeroCuenta);
            
            var registrarPersonaRequest = ConstruirRequestRegistrarPersona(
                datosTitular, provinciaIdAffinity, ciudadIdAffinity, 
                generoIdAffinity, vendedorIdAffinity, zonificacionIdAffinity,
                intervinienteTitular, telefono, tipoTelefonoAcronimo, email,
                venta.IdPlan, tipoCuentaIdAffinity, numeroCuenta);
            
            var (numeroCertificado, ventaId) = await EnviarRegistroPersonaAsync(
                registrarPersonaRequest, cancellationToken);
            
            return (numeroCertificado, ventaId);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al registrar persona en Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { IdVentas, venta.IdVentas.ToString() },
                    { IdPlan, venta.IdPlan.ToString() }
                });
            throw;
        }
    }

    /// <summary>
    /// Obtiene el interviniente titular desde facturación o cliente titular
    /// </summary>
    private async Task<Interviniente> ObtenerIntervinienteTitularAsync(
        Interviniente? intervinienteFacturacion,
        Cliente? clienteTitular,
        CancellationToken cancellationToken)
    {
        if (intervinienteFacturacion != null)
        {
            return intervinienteFacturacion;
        }
        
        if (clienteTitular == null)
        {
            throw new InvalidOperationException("No se puede registrar: el interviniente titular es requerido");
        }
        
        var interviniente = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            clienteTitular.IdIntervinientes, cancellationToken);
        
        if (interviniente == null)
        {
            throw new InvalidOperationException("No se puede registrar: el interviniente titular es requerido");
        }
        
        return interviniente;
    }

    /// <summary>
    /// Prepara y normaliza los datos de ubicación (provincia y ciudad)
    /// </summary>
    private async Task<(string codigoProvincia, string codigoCiudad)> PrepararDatosUbicacionAsync(
        Interviniente intervinienteTitular,
        Venta venta,
        CancellationToken cancellationToken)
    {
        var codigoProvinciaOriginal = intervinienteTitular.IdCatProvincia;
        var codigoProvincia = NormalizarCodigoProvincia(codigoProvinciaOriginal);
        
        if (string.IsNullOrWhiteSpace(codigoProvinciaOriginal) || 
            codigoProvinciaOriginal.Equals(NoAplica, StringComparison.OrdinalIgnoreCase))
        {
            _loggerEventGrid.Warning(
                $"Provincia del interviniente normalizada: '{codigoProvinciaOriginal}' -> '{codigoProvincia}'",
                new Dictionary<string, string>
                {
                    { IdVentas, venta.IdVentas.ToString() },
                    { IdIntervinienteTitular, intervinienteTitular.IdIntervinientes.ToString() },
                    { "IdCatProvinciaOriginal", codigoProvinciaOriginal ?? "null" },
                    { CodigoProvinciaNormalizado, codigoProvincia }
                });
        }

        var codigoCiudadOriginal = intervinienteTitular.IdCatCiudad;
        var codigoCiudad = codigoCiudadOriginal ?? string.Empty;
        
        if (codigoProvincia == "PIC" && 
            (string.IsNullOrWhiteSpace(codigoCiudadOriginal) || 
             codigoCiudadOriginal.Equals(NoAplica, StringComparison.OrdinalIgnoreCase)))
        {
            codigoCiudad = "QUITO";
            _loggerEventGrid.Warning(
                $"Ciudad del interviniente normalizada: '{codigoCiudadOriginal}' -> '{codigoCiudad}' (provincia: {codigoProvincia})",
                new Dictionary<string, string>
                {
                    { IdVentas, venta.IdVentas.ToString() },
                    { IdIntervinienteTitular, intervinienteTitular.IdIntervinientes.ToString() },
                    { "IdCatCiudadOriginal", codigoCiudadOriginal ?? "null" },
                    { CodigoCiudadNormalizado, codigoCiudad }
                });
        }
        
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            throw new InvalidOperationException("No se puede registrar: la ciudad del interviniente es requerida");
        }
        
        return (codigoProvincia, codigoCiudad);
    }

    /// <summary>
    /// Prepara y normaliza los datos de género
    /// </summary>
    private string PrepararDatosGenero(Cliente? clienteTitular, Venta venta)
    {
        var codigoGeneroOriginal = clienteTitular?.IdCatGenero;
        var codigoGenero = NormalizarCodigoGenero(codigoGeneroOriginal);
        
        if (string.IsNullOrWhiteSpace(codigoGeneroOriginal) || 
            (codigoGeneroOriginal != codigoGenero && !Guid.TryParse(codigoGeneroOriginal, out _)))
        {
            _loggerEventGrid.Warning(
                $"Género del cliente titular normalizado: '{codigoGeneroOriginal}' -> '{codigoGenero}'",
                new Dictionary<string, string>
                {
                    { IdVentas, venta.IdVentas.ToString() },
                    { "IdClienteTitular", venta.IdClienteTipoTitular.ToString() },
                    { "IdCatGeneroOriginal", codigoGeneroOriginal ?? "null" },
                    { "CodigoGeneroNormalizado", codigoGenero }
                });
        }
        
        return codigoGenero;
    }

    /// <summary>
    /// Convierte códigos de catálogo a IDs de Affinity desde los catálogos de Affinity
    /// </summary>
    private async Task<(int provinciaId, int ciudadId, int generoId)> ConvertirCodigosAIdsAffinityAsync(
        string codigoProvincia,
        string codigoCiudad,
        string codigoGenero,
        CancellationToken cancellationToken)
    {
        var provinciaId = await ConvertirCodigoProvinciaAIdAffinityAsync(codigoProvincia, cancellationToken);
        if (!provinciaId.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo convertir el código de provincia '{codigoProvincia}' a ID de Affinity. " +
                $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.");
        }

        var ciudadId = await ConvertirCodigoCiudadAIdAffinityAsync(codigoCiudad, provinciaId.Value, cancellationToken);
        if (!ciudadId.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo convertir el código de ciudad '{codigoCiudad}' a ID de Affinity. " +
                $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.");
        }

        var generoId = await ConvertirCodigoGeneroAIdAffinityAsync(codigoGenero, cancellationToken);
        if (!generoId.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo convertir el código de género '{codigoGenero}' a ID de Affinity. " +
                $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.");
        }

        return (provinciaId.Value, ciudadId.Value, generoId.Value);
    }

    /// <summary>
    /// Obtiene los IDs de vendedor y zona de Affinity
    /// </summary>
    private async Task<(int vendedorId, int? zonificacionId)> ObtenerIdsVendedorYZonaAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        var vendedorIdNullable = await ObtenerIdAffinityVendedorAsync(venta.IdVendedor, cancellationToken);
        int vendedorId;
        if (!vendedorIdNullable.HasValue)
        {
            _loggerEventGrid.Warning(
                "No se pudo obtener IdAffinity del vendedor, usando valor hardcodeado",
                new Dictionary<string, string>
                {
                    { "IdVendedor", venta.IdVendedor.ToString() },
                    { "VendedorIdAffinityFallback", "227" }
                });
            vendedorId = 227;
        }
        else
        {
            vendedorId = vendedorIdNullable.Value;
        }

        var zonificacionId = await ObtenerIdAffinityZonaAsync();
        return (vendedorId, zonificacionId);
    }

    /// <summary>
    /// Prepara los datos de contacto (teléfono y email)
    /// </summary>
    private async Task<(string telefono, string tipoTelefonoAcronimo, string email)> PrepararDatosContactoAsync(
        Interviniente intervinienteTitular,
        Interviniente? intervinienteFacturacion,
        Venta venta,
        CancellationToken cancellationToken)
    {
        var (telefono, tipoTelefonoAcronimo, _) = ObtenerDatosTelefono(intervinienteTitular);
        
        var email = intervinienteTitular.CorreoElectronico ?? intervinienteFacturacion?.CorreoElectronico;
        if (string.IsNullOrWhiteSpace(email))
        {
            email = await ObtenerEmailDesdeContactosAsync(venta.IdClienteTipoTitular, cancellationToken);
        }
        
        if (string.IsNullOrWhiteSpace(email))
        {
            _loggerEventGrid.Warning(
                "No se pudo obtener email, usando valor hardcodeado",
                new Dictionary<string, string>
                {
                    { IdVentas, venta.IdVentas.ToString() },
                    { "IdClienteTipoTitular", venta.IdClienteTipoTitular.ToString() },
                    { "EmailFallback", "cliente@ejemplo.com" }
                });
            email = "cliente@ejemplo.com";
        }
        
        return (telefono, tipoTelefonoAcronimo, email);
    }

    /// <summary>
    /// Prepara los datos del método de pago y convierte tipo de cuenta a ID de Affinity
    /// </summary>
    private async Task<(string? tipoCuenta, string numeroCuenta, int tipoCuentaId)> PrepararDatosMetodoPagoAsync(
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken)
    {
        var (_, tipoCuenta, numeroCuenta) = ExtraerDatosMetodoPago(metodoPagoActivo);
        
        if (string.IsNullOrWhiteSpace(numeroCuenta))
        {
            throw new InvalidOperationException("No se puede registrar: el número de cuenta es requerido");
        }

        var tipoCuentaId = await ConvertirCodigoTipoCuentaAIdAffinityAsync(tipoCuenta, cancellationToken);
        if (!tipoCuentaId.HasValue)
        {
            throw new InvalidOperationException($"No se pudo convertir el código de tipo de cuenta '{tipoCuenta}' a ID de Affinity");
        }
        
        return (tipoCuenta, numeroCuenta, tipoCuentaId.Value);
    }

    /// <summary>
    /// Valida que todos los datos requeridos para registrar persona estén presentes
    /// </summary>
    private static void ValidarDatosRequeridosPersona(
        Interviniente intervinienteTitular,
        DatosCliente datosTitular,
        string numeroCuenta)
    {
        if (string.IsNullOrWhiteSpace(intervinienteTitular.Direccion))
        {
            throw new InvalidOperationException("No se puede registrar persona: la dirección es requerida");
        }
        
        if (!datosTitular.FechaNacimiento.HasValue)
        {
            throw new InvalidOperationException("No se puede registrar persona: la fecha de nacimiento es requerida");
        }
    }

    /// <summary>
    /// Construye el request para registrar persona en Affinity
    /// </summary>
    private static object ConstruirRequestRegistrarPersona(
        DatosCliente datosTitular,
        int provinciaId,
        int ciudadId,
        int generoId,
        int vendedorId,
        int? zonificacionId,
        Interviniente intervinienteTitular,
        string telefono,
        string tipoTelefonoAcronimo,
        string email,
        int idPlan,
        int tipoCuentaId,
        string numeroCuenta)
    {
        return new
        {
            codigoIdentificacion = datosTitular.TipoIdentificacion ?? "CED",
            identificacion = datosTitular.NumeroIdentificacion ?? string.Empty,
            nombre = datosTitular.Nombres ?? string.Empty,
            apellido = datosTitular.Apellidos ?? string.Empty,
            generoId = generoId,
            fechaNacimiento = datosTitular.FechaNacimiento!.Value.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            provinciaId = provinciaId,
            vendedorId = vendedorId,
            zonificacionId = zonificacionId,
            ciudadId = ciudadId,
            direccion = intervinienteTitular.Direccion,
            telefono = telefono,
            tipoTelefonoAcronimo = tipoTelefonoAcronimo,
            email = email,
            detallePlanId = idPlan,
            tipoCuentaId = tipoCuentaId,
            numeroCuenta = numeroCuenta,
            aceptacionDigital = true,
            titular = (object?)null
        };
    }

    /// <summary>
    /// Envía la petición para registrar persona en Affinity y procesa la respuesta
    /// </summary>
    private async Task<(string? numeroCertificado, long? ventaId)> EnviarRegistroPersonaAsync(
        object registrarPersonaRequest,
        CancellationToken cancellationToken)
    {
        var httpClient = CrearHttpClientCatalogos();
        var jsonBody = JsonSerializer.Serialize(registrarPersonaRequest);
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
            numeroCertificado = datosElement.TryGetProperty("numeroCertificado", out var certElement)
                ? certElement.GetString()
                : null;
            ventaId = datosElement.TryGetProperty("ventaId", out var ventaIdElement)
                ? ventaIdElement.GetInt64()
                : (long?)null;
        }

        return (numeroCertificado, ventaId);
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

            // Normalizar código de provincia desde la base de datos
            // La BD puede tener: "NO_APLICA", valores vacíos, códigos como "PICH", o GUIDs
            var codigoProvinciaOriginal = intervinienteTitular.IdCatProvincia;
            var codigoProvincia = NormalizarCodigoProvincia(codigoProvinciaOriginal);
            
            // Registrar warning si se usó valor por defecto
            if (string.IsNullOrWhiteSpace(codigoProvinciaOriginal) || 
                codigoProvinciaOriginal.Equals("NO_APLICA", StringComparison.OrdinalIgnoreCase))
            {
                _loggerEventGrid.Warning(
                    $"Provincia del interviniente normalizada: '{codigoProvinciaOriginal}' -> '{codigoProvincia}'",
                    new Dictionary<string, string>
                    {
                        { IdVentas, venta.IdVentas.ToString() },
                        { IdIntervinienteTitular, intervinienteTitular.IdIntervinientes.ToString() },
                        { "IdCatProvinciaOriginal", codigoProvinciaOriginal ?? "null" },
                        { CodigoProvinciaNormalizado, codigoProvincia }
                    });
            }

            // Normalizar código de ciudad si la provincia es Pichincha (PIC)
            var codigoCiudadOriginal = intervinienteTitular.IdCatCiudad;
            var codigoCiudad = codigoCiudadOriginal;
            
            // Si la provincia es Pichincha (PIC) y la ciudad está vacía o es "NO_APLICA", usar QUITO por defecto
            if (codigoProvincia == "PIC" && 
                (string.IsNullOrWhiteSpace(codigoCiudadOriginal) || 
                codigoCiudadOriginal.Equals("NO_APLICA", StringComparison.OrdinalIgnoreCase)))
            {
                codigoCiudad = "QUITO"; // Valor por defecto cuando provincia es Pichincha
                _loggerEventGrid.Warning(
                    $"Ciudad del interviniente normalizada: '{codigoCiudadOriginal}' -> '{codigoCiudad}' (provincia: {codigoProvincia})",
                    new Dictionary<string, string>
                    {
                        { IdVentas, venta.IdVentas.ToString() },
                        { IdIntervinienteTitular, intervinienteTitular.IdIntervinientes.ToString() },
                        { "IdCatCiudadOriginal", codigoCiudadOriginal ?? "null" },
                        { CodigoCiudadNormalizado, codigoCiudad }
                    });
            }
            
            if (string.IsNullOrWhiteSpace(codigoCiudad))
            {
                throw new InvalidOperationException("No se puede registrar propiedad: la ciudad del interviniente es requerida");
            }

            // Convertir códigos de catálogo a IDs de Affinity
            _loggerEventGrid.Warning(
                $"Buscando provincia en catálogo de Affinity: código normalizado = '{codigoProvincia}'",
                new Dictionary<string, string>
                {
                    { IdVentas, venta.IdVentas.ToString() },
                    { CodigoProvinciaOriginal, codigoProvinciaOriginal ?? "null" },
                    { CodigoProvinciaNormalizado, codigoProvincia }
                });
            
            var provinciaIdAffinity = await ConvertirCodigoProvinciaAIdAffinityAsync(
                codigoProvincia, cancellationToken);
            
            if (!provinciaIdAffinity.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo convertir el código de provincia '{codigoProvincia}' a ID de Affinity. " +
                    $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo. " +
                    $"Verifique que el servicio 'saludsa-catalogos-api' esté ejecutándose y accesible.");
            }

            var ciudadIdAffinity = await ConvertirCodigoCiudadAIdAffinityAsync(
                codigoCiudad, provinciaIdAffinity.Value, cancellationToken);
            
            if (!ciudadIdAffinity.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo convertir el código de ciudad '{codigoCiudad}' a ID de Affinity. " +
                    $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.");
            }

            var vendedorIdAffinity = await ObtenerIdAffinityVendedorAsync(venta.IdVendedor, cancellationToken);
            if (!vendedorIdAffinity.HasValue)
            {
                _loggerEventGrid.Warning(
                    "No se pudo obtener el IdAffinity del vendedor, usando valor hardcodeado como fallback",
                    new Dictionary<string, string>
                    {
                        { "IdVendedor", venta.IdVendedor.ToString() },
                        { "VendedorIdAffinityFallback", "227" }
                    });
                vendedorIdAffinity = 227; // Valor hardcodeado por defecto para obtener números de certificado
            }

            // Obtener datos de teléfono
            var (telefono, _, tipoTelefonoId) = ObtenerDatosTelefono(intervinienteTitular);

            // Obtener email: primero desde intervinientes, luego desde Contactos, y finalmente usar hardcode
            var email = intervinienteTitular.CorreoElectronico ?? intervinienteFacturacion?.CorreoElectronico;
            
            if (string.IsNullOrWhiteSpace(email))
            {
                // Intentar obtener desde Clientes.Contactos usando IdClienteTipoTitular
                email = await ObtenerEmailDesdeContactosAsync(venta.IdClienteTipoTitular, cancellationToken);
            }

            if (string.IsNullOrWhiteSpace(email))
            {
                _loggerEventGrid.Warning(
                    "No se pudo obtener el email del cliente, usando valor hardcodeado como fallback",
                    new Dictionary<string, string>
                    {
                        { IdVentas, venta.IdVentas.ToString() },
                        { "IdClienteTipoTitular", venta.IdClienteTipoTitular.ToString() },
                        { "EmailFallback", "cliente@ejemplo.com" }
                    });
                email = "cliente@ejemplo.com"; // Valor hardcodeado por defecto para probar el flujo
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
                    { IdVentas, venta.IdVentas.ToString() },
                    { IdPlan, venta.IdPlan.ToString() }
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
