using System.Net.Http;
using System.Text.Json;
using System.Text;
using Grpc.Core;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Compartido.Grpc.Contratos;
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
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Infraestructura.Constantes;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;
using SaludSa.Ventas.Infraestructura.Servicios.Datos;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para enriquecer un GenerarCertificadoRequest desde los datos de una venta existente
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaServicio : IEnriquecerCertificadoRequestDesdeVentaServicio
{
    private const string IdCatTipoDocumentoCertificado = "CERTIFICADO";
    private const string CodigoCatalogoProvincias = "PROVINCIAS";
    private const string CodigoCatalogoCiudades = "CIUDADES";
    private const string CodigoCatalogoGeneros = "GENEROS";
    
    private static readonly JsonSerializerOptions JsonSerializerOptionsCaseInsensitive = new()
    {
        PropertyNameCaseInsensitive = true
    };
    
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
                    { ClavesLogging.IdVentas, request.IdVentas.ToString() },
                    { ClavesLogging.IdCompania, venta.IdCompania.ToString() },
                    { ClavesLogging.StatusCode, ex.StatusCode.ToString() }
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
            d.IdCatTipoDocumento == ValoresConstantes.IdCatTipoDocumentoCertificado && d.Activo);

        // 7. Obtener métodos de pago del cliente contratante
        var metodosPago = await ObtenerMetodosPagoAsync(venta, cancellationToken);
        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);

        // 8. Extraer datos del método de pago (JSON)
        var (idTipoPago, tipoCuenta, numeroCuenta, _) = ExtraerDatosMetodoPago(metodoPagoActivo);

        // 9. Construir NumeroPoliza desde IdContratoAffinity (contract_id de Affinity)
        var numeroPoliza = documentoCertificado?.IdContratoAffinity.HasValue == true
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
    /// Obtiene el método de pago desde la tabla MetodosPago usando IdMetodosPago de Ventas
    /// Si IdMetodosPago está presente (JSON array), busca específicamente esos métodos de pago
    /// Si no está presente o no se encuentran, busca métodos de pago del cliente contratante (o titular)
    /// </summary>
    private async Task<List<MetodoPagoCliente>> ObtenerMetodosPagoAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        // Intentar obtener métodos de pago desde JSON primero
        var metodosPagoDesdeJson = await ObtenerMetodosPagoDesdeJsonAsync(venta, cancellationToken);
        if (metodosPagoDesdeJson != null && metodosPagoDesdeJson.Count > 0)
        {
            return metodosPagoDesdeJson;
        }

        // Fallback: buscar métodos de pago del cliente
        return await ObtenerMetodosPagoDelClienteAsync(venta, cancellationToken);
    }

    /// <summary>
    /// Obtiene métodos de pago desde el JSON almacenado en IdMetodosPago
    /// </summary>
    private async Task<List<MetodoPagoCliente>?> ObtenerMetodosPagoDesdeJsonAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(venta.IdMetodosPago))
        {
            return null;
        }

        try
        {
            var idsMetodosPago = JsonSerializer.Deserialize<List<Guid>>(venta.IdMetodosPago);
            if (idsMetodosPago == null || idsMetodosPago.Count == 0)
            {
                return null;
            }

            var metodosPagoEncontrados = new List<MetodoPagoCliente>();
            foreach (var idMetodoPago in idsMetodosPago)
            {
                var metodoPago = await _repositorios.MetodoPagoClienteRepositorio.ObtenerPorIdAsync(
                    idMetodoPago, cancellationToken);
                
                if (EsMetodoPagoValido(metodoPago, venta))
                {
                    // EsMetodoPagoValido garantiza que metodoPago no es null cuando retorna true
                    metodosPagoEncontrados.Add(metodoPago!);
                }
            }

            return metodosPagoEncontrados.Count > 0 ? metodosPagoEncontrados : null;
        }
        catch (JsonException)
        {
            // Si falla la deserialización, retornar null para usar el fallback
            return null;
        }
    }

    /// <summary>
    /// Valida que el método de pago pertenezca al cliente contratante o titular
    /// </summary>
    private static bool EsMetodoPagoValido(MetodoPagoCliente? metodoPago, Venta venta)
    {
        return metodoPago != null && 
               (metodoPago.IdClientes == venta.IdClienteTipoContratante || 
                metodoPago.IdClientes == venta.IdClienteTipoTitular);
    }

    /// <summary>
    /// Obtiene métodos de pago del cliente contratante, o del titular si no hay del contratante
    /// </summary>
    private async Task<List<MetodoPagoCliente>> ObtenerMetodosPagoDelClienteAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        var metodosPago = await BuscarMetodosPagoPorClienteAsync(
            venta.IdClienteTipoContratante, cancellationToken);

        // Si no hay métodos de pago del contratante y es diferente del titular, intentar con el titular
        if (metodosPago.Count == 0 && venta.IdClienteTipoContratante != venta.IdClienteTipoTitular)
        {
            metodosPago = await BuscarMetodosPagoPorClienteAsync(
                venta.IdClienteTipoTitular, cancellationToken);
        }

        return metodosPago;
    }

    /// <summary>
    /// Busca métodos de pago activos de un cliente específico
    /// </summary>
    private async Task<List<MetodoPagoCliente>> BuscarMetodosPagoPorClienteAsync(
        Guid idCliente,
        CancellationToken cancellationToken)
    {
        var filtros = new ConsultarMetodosPagoClienteFiltros
        {
            IdClientes = idCliente,
            Activo = true
        };

        return (await _repositorios.MetodoPagoClienteRepositorio.ConsultarTodosAsync(filtros, cancellationToken))
            .ToList();
    }

    /// <summary>
    /// Extrae idTipoPago, TipoCuenta, NumeroCuenta e IdAffinity del JSON de InformacionMetodoPago
    /// Soporta dos formatos:
    /// 1. Tarjeta de crédito: {"NumeroTarjeta":"...","TitularTarjeta":"...","FechaExpiracion":"...","TipoTarjeta":"...","Ultimos4Digitos":"...","IdAffinity":"2"}
    /// 2. Cuenta bancaria: {"NombreBanco":"...","NumeroCuenta":"...","TipoCuenta":"...","Ultimos4Digitos":"...","IdAffinity":"2"}
    /// </summary>
    private static (long idTipoPago, string? tipoCuenta, string? numeroCuenta, int? idAffinity) ExtraerDatosMetodoPago(
        MetodoPagoCliente? metodoPago)
    {
        if (metodoPago == null || string.IsNullOrWhiteSpace(metodoPago.InformacionMetodoPago))
        {
            return (1, null, null, null); // Valor por defecto para idTipoPago
        }

        try
        {
            using var doc = JsonDocument.Parse(metodoPago.InformacionMetodoPago);
            var root = doc.RootElement;

            var idTipoPago = ExtraerIdTipoPago(root);
            var (tipoCuenta, numeroCuenta) = ExtraerDatosCuenta(root);
            var idAffinity = ExtraerIdAffinity(root);

            return (idTipoPago, tipoCuenta, numeroCuenta, idAffinity);
        }
        catch (JsonException)
        {
            // Log del error pero continuar con valores por defecto
            // Si hay error al deserializar, usar valores por defecto
            return (1, null, null, null);
        }
    }

    /// <summary>
    /// Extrae el IdAffinity del elemento JSON raíz
    /// </summary>
    private static int? ExtraerIdAffinity(JsonElement root)
    {
        if (root.TryGetProperty(ClavesLogging.IdAffinity, out var idAffinityElement))
        {
            // Puede venir como string o como número
            if (idAffinityElement.ValueKind == JsonValueKind.String)
            {
                var idAffinityStr = idAffinityElement.GetString();
                if (int.TryParse(idAffinityStr, out var idAffinity))
                {
                    return idAffinity;
                }
            }
            else if (idAffinityElement.ValueKind == JsonValueKind.Number)
            {
                return idAffinityElement.GetInt32();
            }
        }
        return null;
    }

    /// <summary>
    /// Extrae el idTipoPago del elemento JSON raíz
    /// </summary>
    private static long ExtraerIdTipoPago(JsonElement root)
    {
        if (root.TryGetProperty(ClavesJson.IdTipoPago, out var idTipoPagoElement) &&
            idTipoPagoElement.ValueKind == JsonValueKind.Number)
        {
            return idTipoPagoElement.GetInt64();
        }
        return 1; // Valor por defecto
    }

    /// <summary>
    /// Extrae tipoCuenta y numeroCuenta del elemento JSON raíz según diferentes formatos
    /// </summary>
    private static (string? tipoCuenta, string? numeroCuenta) ExtraerDatosCuenta(JsonElement root)
    {
        // Formato 1: Tarjeta de crédito
        if (root.TryGetProperty(ClavesJson.NumeroTarjeta, out var numeroTarjetaElement))
        {
            var numeroCuenta = numeroTarjetaElement.GetString();
            var tipoCuenta = root.TryGetProperty(ClavesJson.TipoTarjeta, out var tipoTarjetaElement)
                ? tipoTarjetaElement.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        // Formato 2: Cuenta bancaria
        if (root.TryGetProperty(ClavesJson.NumeroCuenta, out var numeroCuentaBancariaElement))
        {
            var numeroCuenta = numeroCuentaBancariaElement.GetString();
            var tipoCuenta = root.TryGetProperty(ClavesJson.TipoCuenta, out var tipoCuentaBancariaElement)
                ? tipoCuentaBancariaElement.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        // Formato legacy: TransferenciaBancaria wrapper
        if (root.TryGetProperty(ClavesJson.TransferenciaBancaria, out var transferenciaElement))
        {
            var tipoCuenta = transferenciaElement.TryGetProperty(ClavesJson.TipoCuenta, out var tipoCuentaTransferenciaElement)
                ? tipoCuentaTransferenciaElement.GetString()
                : null;
            var numeroCuenta = transferenciaElement.TryGetProperty(ClavesJson.NumeroCuenta, out var numeroCuentaTransferenciaElement)
                ? numeroCuentaTransferenciaElement.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        // Formato legacy: TipoCuenta directamente en root
        if (root.TryGetProperty(ClavesJson.TipoCuenta, out var tipoCuentaDirecto))
        {
            var tipoCuenta = tipoCuentaDirecto.GetString();
            var numeroCuenta = root.TryGetProperty(ClavesJson.NumeroCuenta, out var numeroCuentaDirecto)
                ? numeroCuentaDirecto.GetString()
                : null;
            return (tipoCuenta, numeroCuenta);
        }

        return (null, null);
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
            var plan = await _servicioCatalogos.ObtenerPlanPorIdAsync((long)idPlan, (long)idEmpresa.Value, cancellationToken);
            return plan?.Nombre;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener el nombre del plan desde el servicio de catálogos",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdPlan, idPlan.ToString() },
                    { ClavesLogging.IdEmpresa, idEmpresa.Value.ToString() }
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
        var venta = await ObtenerVentaAsync(request.IdVentas, cancellationToken);

        // 2. TEMPORAL: Usar idEmpresa = 9 siempre hasta poder obtenerlo de otra manera
        int idEmpresa = 9;

        // 3. Consultar catálogo de planes-con-precios para determinar si es bien o persona y obtener nombre del plan
        (bool esPersona, string? nombrePlanDesdeCatalogo) = await ObtenerTipoPlanYNombreDesdeCatalogoAsync(
            (long)idEmpresa, 
            venta.IdGrupoProducto, 
            venta.IdPlan,
            venta.IdVentas, // Pasar idVentas para verificación temporal cuando idEmpresa = 9
            cancellationToken);
        

        // 4-9. Obtener todos los datos necesarios para el registro
        var datosRegistro = await ObtenerDatosParaRegistroAsync(venta, cancellationToken);

        // 10. Registrar en Affinity (persona o bienes) para obtener número de certificado y id de contrato
        (string? numeroCertificado, long? idContratoAffinity) = await RegistrarEnAffinitySegunTipoAsync(
            esPersona, venta, datosRegistro, cancellationToken);

        // 11. Obtener nombre del plan (usar el del catálogo o fallback)
        var nombrePlan = nombrePlanDesdeCatalogo ?? await ObtenerNombrePlanAsync(venta.IdPlan, (int?)idEmpresa, cancellationToken);

        // 12. Construir el request enriquecido
        var datosRequest = new DatosRequestEnriquecidoConRegistro(
            request, venta, idEmpresa, datosRegistro, numeroCertificado, 
            idContratoAffinity, nombrePlan, idUsuario);
        return ConstruirRequestEnriquecidoConRegistro(datosRequest);
    }

    /// <summary>
    /// Obtiene el tipo de plan (persona/bienes) y el nombre del plan desde el catálogo planes-con-precios
    /// </summary>
    private async Task<(bool esPersona, string? nombrePlan)> ObtenerTipoPlanYNombreDesdeCatalogoAsync(
        long idSponsor,
        int idGrupoProducto,
        int idPlan,
        Guid idVentas, // Agregado para verificación temporal cuando idSponsor = 9
        CancellationToken cancellationToken)
    {
        try
        {
            _loggerEventGrid.Info(
                "Consultando planes-con-precios para determinar tipo de plan",
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() }
                });
            
            var httpClient = CrearHttpClientCatalogos();
            var response = await ConsultarPlanesConPreciosAsync(httpClient, idSponsor, idGrupoProducto, cancellationToken);
            
            if (response == null)
            {
                _loggerEventGrid.Warning(
                    "La respuesta de planes-con-precios es null. No se puede determinar tipo de plan desde este catálogo.",
                    new Dictionary<string, string>
                    {
                        { ClavesLogging.IdSponsor, idSponsor.ToString() },
                        { ClavesLogging.IdGrupoProducto, idGrupoProducto.ToString() },
                        { ClavesLogging.IdPlan, idPlan.ToString() }
                    });
                
                return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, idVentas, cancellationToken);
            }

            var planesResponse = DeserializarRespuestaPlanesConPrecios(response, idSponsor, idGrupoProducto, idPlan);
            if (planesResponse == null)
            {
                _loggerEventGrid.Warning(
                    "No se pudo deserializar la respuesta de planes-con-precios. El JSON puede estar vacío o en formato incorrecto.",
                    new Dictionary<string, string>
                    {
                        { ClavesLogging.IdSponsor, idSponsor.ToString() },
                        { ClavesLogging.IdGrupoProducto, idGrupoProducto.ToString() },
                        { ClavesLogging.IdPlan, idPlan.ToString() },
                        { ClavesLogging.ResponseContent, response.Length > 500 ? string.Concat(response.AsSpan(0, 500), "...") : response }
                    });
                
                return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, idVentas, cancellationToken);
            }

            return await ProcesarRespuestaPlanesConPreciosAsync(planesResponse!.Value, idSponsor, idPlan, idVentas, cancellationToken);
        }
        catch (HttpRequestException httpEx)
        {
            _loggerEventGrid.Error(
                "El servicio de catálogos no está disponible (HTTP error) al consultar planes-con-precios. Usando fallback",
                httpEx,
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() }
                });
            
            return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, idVentas, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar planes-con-precios. Usando fallback",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() }
                });
            
            return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, idVentas, cancellationToken);
        }
    }

    /// <summary>
    /// Consulta el endpoint de planes-con-precios
    /// </summary>
    private static async Task<string?> ConsultarPlanesConPreciosAsync(
        HttpClient httpClient,
        long idSponsor,
        int idGrupoProducto,
        CancellationToken cancellationToken)
    {
        var requestBody = new
        {
            idSponsor = idSponsor,
            idGruposProducto = new[] { (long)idGrupoProducto }
        };

        var jsonBody = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(jsonBody, Encoding.UTF8, ValoresConstantes.ApplicationJson);

        var response = await httpClient.PostAsync("/api/catalogos/v1/catalogo/planes-con-precios", content, cancellationToken);
        
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
        
        if (string.IsNullOrWhiteSpace(responseContent))
        {
            return null;
        }

        return responseContent;
    }

    /// <summary>
    /// Deserializa la respuesta JSON de planes-con-precios
    /// </summary>
    private JsonElement? DeserializarRespuestaPlanesConPrecios(
        string responseContent,
        long idSponsor,
        int idGrupoProducto,
        int idPlan)
    {
        try
        {
            var jsonElement = JsonSerializer.Deserialize<JsonElement>(responseContent);
            
            return jsonElement;
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta JSON del catálogo planes-con-precios",
                jsonEx,
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdGrupoProducto, idGrupoProducto.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() },
                    { ClavesLogging.ResponseContent, responseContent.Length > 500 ? string.Concat(responseContent.AsSpan(0, 500), "...") : responseContent }
                });
            return null;
        }
    }

    /// <summary>
    /// Procesa la respuesta de planes-con-precios y busca el plan específico
    /// </summary>
    private async Task<(bool esPersona, string? nombrePlan)> ProcesarRespuestaPlanesConPreciosAsync(
        JsonElement planesResponse,
        long idSponsor,
        int idPlan,
        Guid idVentas, // Agregado para verificación temporal cuando idSponsor = 9
        CancellationToken cancellationToken)
    {
        var planesArray = ExtraerArrayPlanes(planesResponse);
        var resultado = BuscarPlanEnPlanesConPrecios(planesArray, idPlan);

        if (resultado.encontrado && resultado.esPersona.HasValue)
        {
            bool esPersonaValue = resultado.esPersona.Value;
            
            _loggerEventGrid.Info(
                $"Tipo de plan encontrado en planes-con-precios: {(esPersonaValue ? "PERSONA" : "BIENES")}",
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() },
                    { ClavesLogging.EsPersona, esPersonaValue.ToString() },
                    { ClavesLogging.NombrePlan, resultado.nombrePlan ?? "null" }
                });
            
            return (esPersonaValue, resultado.nombrePlan);
        }
        else if (resultado.encontrado && !resultado.esPersona.HasValue)
        {
            _loggerEventGrid.Warning(
                "Plan encontrado en planes-con-precios pero no se pudo determinar el tipo (esPersona es null). El plan no tiene información de tipo (tipoProducto, plan_product_type_name, tipoCliente).",
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() },
                    { ClavesLogging.NombrePlan, resultado.nombrePlan ?? "null" }
                });
            
            return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, resultado.nombrePlan, idVentas, cancellationToken);
        }

        // Si no encontramos el plan, usar fallback
        _loggerEventGrid.Warning(
            $"Plan con IdPlan={idPlan} no encontrado en la respuesta de planes-con-precios.",
            new Dictionary<string, string>
            {
                { ClavesLogging.IdSponsor, idSponsor.ToString() },
                { ClavesLogging.IdPlan, idPlan.ToString() }
            });
        
        return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, null, idVentas, cancellationToken);
    }

    /// <summary>
    /// Maneja el fallback cuando no se puede determinar el tipo de plan desde planes-con-precios
    /// TEMPORAL: Si idSponsor = 9, verifica si la venta tiene inmuebles para determinar si es bienes o persona
    /// </summary>
    private async Task<(bool esPersona, string? nombrePlan)> ManejarFallbackTipoPlanAsync(
        long idSponsor,
        int idPlan,
        string? nombrePlanDesdeCatalogo,
        Guid idVentas, // Agregado para verificación temporal cuando idSponsor = 9
        CancellationToken cancellationToken)
    {
        _loggerEventGrid.Warning(
            "No se pudo determinar el tipo de plan desde planes-con-precios. Intentando determinar desde catálogo de planes.",
            new Dictionary<string, string>
            {
                { ClavesLogging.IdSponsor, idSponsor.ToString() },
                { ClavesLogging.IdPlan, idPlan.ToString() },
                { ClavesLogging.NombrePlan, nombrePlanDesdeCatalogo ?? "null" },
                { ClavesLogging.IdVentas, idVentas.ToString() }
            });
        
        // TEMPORAL: Si idSponsor = 9, verificar si la venta tiene inmuebles para determinar tipo
        if (idSponsor == 9)
        {
            _loggerEventGrid.Info(
                "IdSponsor = 9 detectado. Verificando inmuebles de la venta para determinar tipo de plan (TEMPORAL).",
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdVentas, idVentas.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() }
                });
            
            var tieneInmuebles = await VerificarSiVentaTieneInmueblesAsync(idVentas, cancellationToken);
            var esPersona = !tieneInmuebles; // Si tiene inmuebles = BIENES (false), si no = PERSONA (true)
            
            _loggerEventGrid.Info(
                $"Tipo de plan determinado por verificación de inmuebles (idSponsor=9): {(esPersona ? "PERSONA" : "BIENES")}",
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdVentas, idVentas.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() },
                    { ClavesLogging.EsPersona, esPersona.ToString() },
                    { "TieneInmuebles", tieneInmuebles.ToString() }
                });
            
            return (esPersona, nombrePlanDesdeCatalogo);
        }
        
        // Si no es idSponsor = 9, usar el método normal
        var esPersonaNormal = await DeterminarTipoPlanAsync(idSponsor, 0, idPlan, cancellationToken);
        
        _loggerEventGrid.Info(
            $"Tipo de plan determinado desde fallback: {(esPersonaNormal ? "PERSONA" : "BIENES")}",
            new Dictionary<string, string>
            {
                { ClavesLogging.IdSponsor, idSponsor.ToString() },
                { ClavesLogging.IdPlan, idPlan.ToString() },
                { ClavesLogging.EsPersona, esPersonaNormal.ToString() }
            });
        
        return (esPersonaNormal, nombrePlanDesdeCatalogo);
    }

    /// <summary>
    /// Obtiene la venta por ID o lanza excepción si no existe
    /// </summary>
    private async Task<Venta> ObtenerVentaAsync(Guid idVentas, CancellationToken cancellationToken)
    {
        var venta = await _repositorios.VentaRepositorio.ObtenerPorIdAsync(idVentas, cancellationToken);
        if (venta == null)
        {
            throw new InvalidOperationException($"No se encontró la venta con ID {idVentas}");
        }
        return venta;
    }

    /// <summary>
    /// Obtiene el idEmpresa (IdAffinity) desde CompaniaNegocio usando gRPC
    /// Si no se puede obtener, retorna 9 por defecto para pruebas
    /// </summary>
    private async Task<int> ObtenerIdEmpresaDesdeCompaniaAsync(Guid idCompania, Guid idVentas, CancellationToken cancellationToken)
    {
        try
        {
            var (idAffinity, encontrado) = await _grpcClientes.UsuariosGrpcClient.ObtenerIdAffinityPorCompaniaAsync(
                idCompania, cancellationToken);

            if (encontrado && idAffinity.HasValue)
            {
                return idAffinity.Value;
            }
        }
        catch (RpcException ex) when (ex.StatusCode == Grpc.Core.StatusCode.NotFound || ex.StatusCode == Grpc.Core.StatusCode.Unavailable)
        {
            _loggerEventGrid.Warning(
                "No se pudo obtener IdAffinity desde CompaniaNegocio mediante gRPC, usando valor por defecto 9",
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdCompania, idCompania.ToString() },
                    { ClavesLogging.StatusCode, ex.StatusCode.ToString() }
                });
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Warning(
                "Error al obtener IdAffinity desde CompaniaNegocio mediante gRPC, usando valor por defecto 9",
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdVentas, idVentas.ToString() },
                    { ClavesLogging.IdCompania, idCompania.ToString() },
                    { "Error", ex.Message }
                });
        }

        return 9; // Valor por defecto para pruebas
    }


    /// <summary>
    /// Obtiene todos los datos necesarios para el registro en Affinity
    /// </summary>
    private async Task<DatosRegistroAffinity> ObtenerDatosParaRegistroAsync(Venta venta, CancellationToken cancellationToken)
    {
        var datosTitular = await ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        var intervinienteFacturacion = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion, cancellationToken);
        var metodosPago = await ObtenerMetodosPagoAsync(venta, cancellationToken);
        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);
        var (idTipoPago, tipoCuenta, numeroCuenta, _) = ExtraerDatosMetodoPago(metodoPagoActivo);
        var idTipoCliente = CalcularIdTipoCliente(venta);
        var clienteTitular = await _repositorios.ClienteRepositorio.ObtenerPorIdAsync(
            venta.IdClienteTipoTitular, cancellationToken);

        return new DatosRegistroAffinity
        {
            DatosTitular = datosTitular,
            IntervinienteFacturacion = intervinienteFacturacion,
            MetodoPagoActivo = metodoPagoActivo,
            IdTipoPago = idTipoPago,
            TipoCuentaValor = tipoCuenta,
            NumeroCuentaValor = numeroCuenta,
            IdTipoCliente = (int)idTipoCliente,
            ClienteTitular = clienteTitular
        };
    }

    /// <summary>
    /// Registra en Affinity según el tipo de plan (persona o bienes)
    /// </summary>
    private async Task<(string? numeroCertificado, long? idContratoAffinity)> RegistrarEnAffinitySegunTipoAsync(
        bool esPersona,
        Venta venta,
        DatosRegistroAffinity datosRegistro,
        CancellationToken cancellationToken)
    {
        if (esPersona)
        {
            var resultadoPersona = await RegistrarPersonaEnAffinityAsync(
                venta,
                datosRegistro.DatosTitular,
                datosRegistro.IntervinienteFacturacion,
                datosRegistro.ClienteTitular,
                datosRegistro.MetodoPagoActivo,
                cancellationToken);
            
            return (resultadoPersona.NumeroCertificado, resultadoPersona.VentaId);
        }
        else
        {
            var resultadoBienes = await RegistrarBienesEnAffinityAsync(
                venta,
                datosRegistro.DatosTitular,
                datosRegistro.IntervinienteFacturacion,
                datosRegistro.ClienteTitular,
                datosRegistro.MetodoPagoActivo,
                cancellationToken);
            
            return (resultadoBienes.NumeroCertificado, resultadoBienes.ContratoId);
        }
    }


    /// <summary>
    /// Construye el GenerarCertificadoRequest enriquecido con todos los datos
    /// </summary>
    private static GenerarCertificadoRequest ConstruirRequestEnriquecidoConRegistro(
        DatosRequestEnriquecidoConRegistro datos)
    {
        var numeroPoliza = datos.IdContratoAffinity?.ToString();

        return new GenerarCertificadoRequest(
            idEmpresa: datos.IdEmpresa,
            idTipoCliente: datos.DatosRegistro.IdTipoCliente,
            idPlan: datos.Venta.IdPlan,
            idTipoPago: datos.DatosRegistro.IdTipoPago,
            NombresCompletos: datos.DatosRegistro.DatosTitular.NombresCompletos,
            SoloNombres: datos.DatosRegistro.DatosTitular.Nombres,
            SoloApellidos: datos.DatosRegistro.DatosTitular.Apellidos,
            NumeroIdentificacion: datos.DatosRegistro.DatosTitular.NumeroIdentificacion,
            TipoIdentificacion: datos.DatosRegistro.DatosTitular.TipoIdentificacion,
            TipoIdentificacion2: datos.DatosRegistro.DatosTitular.TipoIdentificacion2,
            NumeroIdentificacion2: datos.DatosRegistro.IntervinienteFacturacion?.NumeroIdentificacion,
            FechaNacimiento: datos.DatosRegistro.DatosTitular.FechaNacimiento,
            NombrePlan: datos.PlanNombre,
            NumeroPoliza: numeroPoliza,
            PrecioMensual: datos.Venta.Monto,
            HtmlCoberturas: null,
            TipoCuenta: datos.DatosRegistro.TipoCuentaValor,
            NumeroCuenta: datos.DatosRegistro.NumeroCuentaValor,
            DirectorioBase: null,
            EstadoVentaCodigo: datos.Venta.IdCatEstado,
            NumeroCertificado: datos.NumeroCertificado,
            IdVentas: datos.Request.IdVentas,
            IdGeneradoPorUsuario: datos.IdUsuario,
            IdContratoAffinity: datos.IdContratoAffinity.HasValue && datos.IdContratoAffinity.Value <= int.MaxValue && datos.IdContratoAffinity.Value >= int.MinValue 
                ? (int?)datos.IdContratoAffinity.Value 
                : null
        );
    }



    /// <summary>
    /// Crea y configura un HttpClient para consultar el servicio de catálogos
    /// </summary>
    private HttpClient CrearHttpClientCatalogos()
    {
        var catalogosBaseUrl = _configuration[ValoresConstantes.CatalogosApiBaseUrl];
        if (string.IsNullOrWhiteSpace(catalogosBaseUrl))
        {
            throw new InvalidOperationException($"La configuración '{ValoresConstantes.CatalogosApiBaseUrl}' no está definida");
        }

        var httpClient = _httpClientFactory.CreateClient();
        httpClient.BaseAddress = new Uri(catalogosBaseUrl);
        httpClient.Timeout = TimeSpan.FromSeconds(30);
        return httpClient;
    }

    /// <summary>
    /// Extrae el array de planes/productos de la respuesta JSON del servicio de catálogos
    /// Soporta múltiples estructuras: data.planes, data.productos, data (array), datos.planes, datos.productos, datos (array), raíz (array)
    /// </summary>
    private static JsonElement? ExtraerArrayPlanes(JsonElement planesResponse)
    {
        // Si la respuesta es directamente un array, retornarlo
        if (planesResponse.ValueKind == JsonValueKind.Array)
        {
            return planesResponse;
        }

        // Intentar estructura POST (data.planes o data.productos)
        var resultadoData = ExtraerArrayPlanesDesdeData(planesResponse);
        if (resultadoData.HasValue)
        {
            return resultadoData.Value;
        }

        // También intentar con "datos" (versión en español)
        var resultadoDatos = ExtraerArrayPlanesDesdeDatos(planesResponse);
        if (resultadoDatos.HasValue)
        {
            return resultadoDatos.Value;
        }

        // Intentar buscar productos o planes directamente en la raíz
        var resultadoRaiz = BuscarArrayEnRaiz(planesResponse);
        if (resultadoRaiz.HasValue)
        {
            return resultadoRaiz.Value;
        }

        return null;
    }

    /// <summary>
    /// Busca array de planes en propiedades de la raíz
    /// </summary>
    private static JsonElement? BuscarArrayEnRaiz(JsonElement planesResponse)
    {
        var propiedadesRaiz = new[] 
        { 
            (ClavesJson.PlanesAgrupados, "raíz.planesAgrupados"),
            (ClavesJson.Productos, "raíz.productos"),
            (ClavesJson.Planes, "raíz.planes")
        };

        foreach (var (propiedad, _) in propiedadesRaiz)
        {
            var resultado = BuscarArrayEnPropiedad(planesResponse, propiedad);
            if (resultado.HasValue)
            {
                return resultado.Value;
            }
        }

        return null;
    }


    /// <summary>
    /// Extrae el array de planes desde la propiedad "data"
    /// </summary>
    private static JsonElement? ExtraerArrayPlanesDesdeData(JsonElement planesResponse)
    {
        if (!planesResponse.TryGetProperty(ClavesJson.Data, out var dataElement))
            return null;

        // Buscar planesAgrupados primero (estructura de planes-con-precios)
        var resultado = BuscarArrayEnPropiedad(dataElement, ClavesJson.PlanesAgrupados);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(dataElement, ClavesJson.Productos);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(dataElement, ClavesJson.Planes);
        if (resultado.HasValue)
            return resultado.Value;

        // Intentar estructura GET (data es array directamente)
        if (dataElement.ValueKind == JsonValueKind.Array)
        {
            return dataElement;
        }

        return null;
    }

    /// <summary>
    /// Busca un array en una propiedad del JsonElement
    /// </summary>
    private static JsonElement? BuscarArrayEnPropiedad(JsonElement elemento, string nombrePropiedad)
    {
        if (elemento.TryGetProperty(nombrePropiedad, out var propiedadElement) && 
            propiedadElement.ValueKind == JsonValueKind.Array)
        {
            return propiedadElement;
        }
        return null;
    }

    /// <summary>
    /// Extrae el array de planes desde la propiedad "datos"
    /// </summary>
    private static JsonElement? ExtraerArrayPlanesDesdeDatos(JsonElement planesResponse)
    {
        if (!planesResponse.TryGetProperty(ClavesJson.Datos, out var datosElement))
            return null;

        // Buscar planesAgrupados primero (estructura de planes-con-precios)
        var resultado = BuscarArrayEnPropiedad(datosElement, ClavesJson.PlanesAgrupados);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(datosElement, ClavesJson.Productos);
        if (resultado.HasValue)
            return resultado.Value;

        resultado = BuscarArrayEnPropiedad(datosElement, ClavesJson.Planes);
        if (resultado.HasValue)
            return resultado.Value;

        // Intentar estructura GET (datos es array directamente)
        if (datosElement.ValueKind == JsonValueKind.Array)
        {
            return datosElement;
        }

        return null;
    }

    /// <summary>
    /// Busca un plan en un array de planes con precios y determina si es de tipo persona
    /// Soporta dos estructuras:
    /// 1. Estructura simple: array de planes con planId directo
    /// 2. Estructura planesAgrupados: array con variantes anidadas (contenido/estructura/contenidoEstructura -> mensual/anual -> planId)
    /// </summary>
    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnPlanesConPrecios(JsonElement? planesArray, int idPlan)
    {
        if (!planesArray.HasValue || planesArray.Value.ValueKind != JsonValueKind.Array)
        {
            return (false, null, null);
        }

        foreach (var plan in planesArray.Value.EnumerateArray())
        {
            // Primero intentar estructura simple (planId directo)
            var resultadoSimple = BuscarPlanEnEstructuraSimple(plan, idPlan);
            if (resultadoSimple.encontrado)
            {
                return resultadoSimple;
            }

            // Si no se encontró en estructura simple, intentar estructura planesAgrupados (variantes anidadas)
            var resultadoAgrupado = BuscarPlanEnEstructuraAgrupada(plan, idPlan);
            if (resultadoAgrupado.encontrado)
            {
                return resultadoAgrupado;
            }
        }
        return (false, null, null);
    }

    /// <summary>
    /// Busca un plan en estructura simple (planId directo en el elemento)
    /// </summary>
    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnEstructuraSimple(JsonElement plan, int idPlan)
    {
        // Buscar por "id" o "plan_id" según la estructura
        long? planId = null;
        if (plan.TryGetProperty(ClavesJson.Id, out var planIdElement))
        {
            planId = planIdElement.GetInt64();
        }
        else if (plan.TryGetProperty(ClavesJson.PlanIdAlt, out var planIdElement2))
        {
            planId = planIdElement2.GetInt64();
        }
        else if (plan.TryGetProperty(ClavesJson.PlanId, out var planIdElement3))
        {
            planId = planIdElement3.GetInt64();
        }

        if (!planId.HasValue || planId.Value != (long)idPlan)
        {
            return (false, null, null);
        }

        string? nombrePlan = null;
        if (plan.TryGetProperty(ClavesJson.NombrePlanJson, out var nombrePlanElement))
        {
            nombrePlan = nombrePlanElement.GetString();
        }
        else if (plan.TryGetProperty(ClavesJson.ClaveNombre, out var nombreElement))
        {
            nombrePlan = nombreElement.GetString();
        }

        // Buscar el tipo de plan en diferentes ubicaciones del JSON
        var tipoPlanResultado = BuscarTipoPlanEnPlan(plan);
        if (tipoPlanResultado.HasValue)
        {
            return (true, tipoPlanResultado.Value, nombrePlan);
        }

        // Si encontramos el plan pero no podemos determinar el tipo, retornar encontrado pero sin tipo
        return (true, null, nombrePlan);
    }

    /// <summary>
    /// Busca un plan en estructura planesAgrupados (variantes anidadas)
    /// Estructura: variantes -> contenido/estructura/contenidoEstructura -> mensual/anual -> planId
    /// </summary>
    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnEstructuraAgrupada(JsonElement planAgrupado, int idPlan)
    {
        // Buscar en variantes
        if (!planAgrupado.TryGetProperty(ClavesJson.Variantes, out var variantesElement) || 
            variantesElement.ValueKind != JsonValueKind.Object)
        {
            return (false, null, null);
        }

        // Buscar en cada tipo de variante: contenido, estructura, contenidoEstructura
        var tiposVariante = new[] { ClavesJson.Contenido, ClavesJson.Estructura, ClavesJson.ContenidoEstructura };
        foreach (var tipoVariante in tiposVariante)
        {
            var resultado = BuscarPlanEnVariante(variantesElement, tipoVariante, planAgrupado, idPlan);
            if (resultado.encontrado)
            {
                return resultado;
            }
        }

        return (false, null, null);
    }

    /// <summary>
    /// Busca un plan en una variante específica (contenido, estructura, contenidoEstructura)
    /// </summary>
    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnVariante(
        JsonElement variantesElement, 
        string tipoVariante, 
        JsonElement planAgrupado, 
        int idPlan)
    {
        if (!variantesElement.TryGetProperty(tipoVariante, out var varianteElement) ||
            varianteElement.ValueKind != JsonValueKind.Object)
        {
            return (false, null, null);
        }

        // Buscar en mensual y anual
        var periodicidades = new[] { ClavesJson.Mensual, ClavesJson.Anual };
        foreach (var periodicidad in periodicidades)
        {
            var resultado = BuscarPlanEnPeriodicidad(varianteElement, periodicidad, planAgrupado, idPlan);
            if (resultado.encontrado)
            {
                return resultado;
            }
        }

        return (false, null, null);
    }

    /// <summary>
    /// Busca un plan en una periodicidad específica (mensual/anual)
    /// </summary>
    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnPeriodicidad(
        JsonElement varianteElement,
        string periodicidad,
        JsonElement planAgrupado,
        int idPlan)
    {
        if (!varianteElement.TryGetProperty(periodicidad, out var precioElement) ||
            precioElement.ValueKind != JsonValueKind.Object)
        {
            return (false, null, null);
        }

        // Buscar planId en el elemento de precio
        if (!precioElement.TryGetProperty(ClavesJson.PlanId, out var planIdElement) &&
            !precioElement.TryGetProperty(ClavesJson.PlanIdAlt, out planIdElement))
        {
            return (false, null, null);
        }

        var planId = planIdElement.GetInt64();
        if (planId != (long)idPlan)
        {
            return (false, null, null);
        }

        // Plan encontrado, extraer información
        var nombrePlan = ExtraerNombrePlan(precioElement, planAgrupado);

        // Buscar el tipo de plan en el planAgrupado (no en el precio)
        var tipoPlanResultado = BuscarTipoPlanEnPlan(planAgrupado);
        if (tipoPlanResultado.HasValue)
        {
            return (true, tipoPlanResultado.Value, nombrePlan);
        }

        // Si encontramos el plan pero no podemos determinar el tipo
        return (true, null, nombrePlan);
    }

    /// <summary>
    /// Extrae el nombre del plan desde precioElement o planAgrupado
    /// </summary>
    private static string? ExtraerNombrePlan(JsonElement precioElement, JsonElement planAgrupado)
    {
        if (precioElement.TryGetProperty(ClavesJson.NombrePlanJson, out var nombrePlanElement))
        {
            return nombrePlanElement.GetString();
        }
        
        if (planAgrupado.TryGetProperty(ClavesJson.NombrePlanJson, out var nombrePlanAgrupado))
        {
            return nombrePlanAgrupado.GetString();
        }

        return null;
    }


    /// <summary>
    /// Busca el tipo de plan (persona/bienes) en diferentes ubicaciones del elemento plan JSON
    /// </summary>
    private static bool? BuscarTipoPlanEnPlan(JsonElement plan)
    {
        var resultado = BuscarTipoPlanEnMetadata(plan);
        if (resultado.HasValue)
        {
            return resultado.Value;
        }

        resultado = BuscarTipoPlanPorPlanProductTypeName(plan);
        if (resultado.HasValue)
        {
            return resultado.Value;
        }

        resultado = BuscarTipoPlanPorTipoCliente(plan);
        if (resultado.HasValue)
        {
            return resultado.Value;
        }

        resultado = BuscarTipoPlanPorTipoProducto(plan);
        if (resultado.HasValue)
        {
            return resultado.Value;
        }

        return null;
    }


    /// <summary>
    /// Busca el tipo de plan en la sección metadata del JSON
    /// </summary>
    private static bool? BuscarTipoPlanEnMetadata(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJson.Metadata, out var metadataElement))
            return null;

        if (!metadataElement.TryGetProperty(ClavesJson.TipoProducto, out var tipoProductoElement))
            return null;

        var tipoProducto = tipoProductoElement.GetString();
        if (string.IsNullOrWhiteSpace(tipoProducto))
            return null;

        return ConvertirTipoProductoATipoPlan(tipoProducto);
    }

    /// <summary>
    /// Busca el tipo de plan por plan_product_type_name
    /// </summary>
    private static bool? BuscarTipoPlanPorPlanProductTypeName(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJson.PlanProductTypeName, out var planProductTypeElement))
            return null;

        var planProductType = planProductTypeElement.GetString();
        if (string.IsNullOrWhiteSpace(planProductType))
            return null;

        return ConvertirTipoProductoATipoPlan(planProductType);
    }

    /// <summary>
    /// Busca el tipo de plan por tipoCliente
    /// </summary>
    private static bool? BuscarTipoPlanPorTipoCliente(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJson.TipoCliente, out var tipoClienteElement))
            return null;

        var tipoCliente = tipoClienteElement.GetString();
        if (string.IsNullOrWhiteSpace(tipoCliente))
            return null;

        var tipoClienteUpper = tipoCliente.ToUpperInvariant();
        if (tipoClienteUpper == ValoresTipoPlan.Natural)
            return true;
        if (tipoClienteUpper == ValoresTipoPlan.Juridica || tipoClienteUpper == ValoresTipoPlan.JuridicaConAcento)
            return false;

        return null;
    }

    /// <summary>
    /// Busca el tipo de plan por tipoProducto
    /// </summary>
    private static bool? BuscarTipoPlanPorTipoProducto(JsonElement plan)
    {
        if (!plan.TryGetProperty(ClavesJson.TipoProducto, out var tipoProductoDirecto))
            return null;

        var tipoProducto = tipoProductoDirecto.GetString();
        if (string.IsNullOrWhiteSpace(tipoProducto))
            return null;

        return ConvertirTipoProductoATipoPlan(tipoProducto);
    }

    /// <summary>
    /// Convierte un string de tipo producto a bool? (true = persona, false = bienes, null = desconocido)
    /// </summary>
    private static bool? ConvertirTipoProductoATipoPlan(string tipoProducto)
    {
        var tipoProductoUpper = tipoProducto.ToUpperInvariant();
        if (tipoProductoUpper == ValoresTipoPlan.Persona)
            return true;
        if (tipoProductoUpper == ValoresTipoPlan.Bienes || tipoProductoUpper == ValoresTipoPlan.Propiedad || tipoProductoUpper == ValoresTipoPlan.Propiedades)
            return false;
        return null;
    }

    /// <summary>
    /// Busca un plan en un array y determina si es de tipo persona
    /// </summary>
    private static bool? BuscarTipoPlanEnArray(JsonElement planesArray, int idPlan)
    {
        foreach (var plan in planesArray.EnumerateArray())
        {
            var planId = ObtenerPlanIdDelElemento(plan);
            if (planId.HasValue && planId.Value == (long)idPlan)
            {
                return BuscarTipoPlanEnPlan(plan);
            }
        }
        return null;
    }

    /// <summary>
    /// Obtiene el ID del plan desde un elemento JSON (busca en "id" o "plan_id")
    /// </summary>
    private static long? ObtenerPlanIdDelElemento(JsonElement plan)
    {
        if (plan.TryGetProperty(ClavesJson.Id, out var planIdElement))
        {
            return planIdElement.GetInt64();
        }
        if (plan.TryGetProperty(ClavesJson.PlanIdAlt, out var planIdElement2))
        {
            return planIdElement2.GetInt64();
        }
        return null;
    }


    /// <summary>
    /// Convierte un IdAffinity de long a int, validando el rango
    /// </summary>
    private static int? ConvertirIdAffinityLongAInt(long idAffinityLong)
    {
        if (idAffinityLong > int.MaxValue || idAffinityLong < int.MinValue)
        {
            return null;
        }
        return (int)idAffinityLong;
    }

    /// <summary>
    /// Agrega información de provincia para logging
    /// </summary>
    private static void AgregarProvinciaParaLogging(AffinityDtos.ProvinciaDto provincia, int idAffinity, List<string> provinciasEncontradas)
    {
        if (!string.IsNullOrWhiteSpace(provincia.Code) || !string.IsNullOrWhiteSpace(provincia.Name))
        {
            provinciasEncontradas.Add($"id:{idAffinity} code:{provincia.Code} name:{provincia.Name}");
        }
    }

    /// <summary>
    /// Busca una provincia por código y retorna su ID si se encuentra
    /// </summary>
    private static int? BuscarProvinciaPorCodigo(string? codeValue, string codigoNormalizado, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(codeValue))
        {
            return null;
        }

        var codeNormalizado = codeValue.Trim().ToUpperInvariant();
        if (codeNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idAffinity;
        }
        
        return null;
    }




    /// <summary>
    /// Busca una provincia por nombre y retorna su ID si se encuentra
    /// </summary>
    private static int? BuscarProvinciaPorNombre(string? nameValue, string codigoNormalizado, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(nameValue))
        {
            return null;
        }

        var nameNormalizado = nameValue.Trim().ToUpperInvariant();
        if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
            nameNormalizado.Contains(codigoNormalizado, StringComparison.OrdinalIgnoreCase) ||
            codigoNormalizado.Contains(nameNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idAffinity;
        }
        
        return null;
    }


    /// <summary>
    /// Convierte un IdAffinity de ciudad de long a int, validando el rango
    /// </summary>
    private static int? ConvertirIdCiudadLongAInt(long idCiudadLong)
    {
        if (idCiudadLong > int.MaxValue || idCiudadLong < int.MinValue)
        {
            return null;
        }
        return (int)idCiudadLong;
    }

    /// <summary>
    /// Agrega información de ciudad para logging
    /// </summary>
    private static void AgregarCiudadParaLogging(AffinityDtos.CiudadDto ciudad, int idValue, List<string> ciudadesEncontradas)
    {
        if (!string.IsNullOrWhiteSpace(ciudad.Code) || !string.IsNullOrWhiteSpace(ciudad.Name))
        {
            ciudadesEncontradas.Add($"id:{idValue} code:{ciudad.Code ?? string.Empty} name:{ciudad.Name ?? string.Empty}");
        }
    }

    /// <summary>
    /// Busca una ciudad por código y retorna su ID si se encuentra
    /// </summary>
    private static int? BuscarCiudadPorCodigo(string? codeValue, string codigoNormalizado, int idValue)
    {
        if (string.IsNullOrWhiteSpace(codeValue))
        {
            return null;
        }

        var codeNormalizadoEncontrado = codeValue.Trim().ToUpperInvariant();
        if (codeNormalizadoEncontrado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idValue;
        }
        
        return null;
    }

    /// <summary>
    /// Busca una ciudad por nombre y retorna su ID si se encuentra
    /// </summary>
    private static int? BuscarCiudadPorNombre(string? nameValue, string codigoNormalizado, int idValue)
    {
        if (string.IsNullOrWhiteSpace(nameValue))
        {
            return null;
        }

        var nameNormalizado = nameValue.Trim().ToUpperInvariant();
        if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idValue;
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
            var content = new StringContent(jsonBody, Encoding.UTF8, ValoresConstantes.ApplicationJson);

            var response = await httpClient.PostAsync("/api/catalogos/v1/catalogo/planes", content, cancellationToken);
            
            var (responseContent, usarGetSinFiltro) = await ProcesarRespuestaPostPlanesAsync(
                response, cancellationToken);

            // Si necesitamos usar GET sin filtro (porque el POST falló con "No se encontraron resultados")
            var contenidoFinal = await ObtenerContenidoConGetSiEsNecesarioAsync(
                httpClient, usarGetSinFiltro, responseContent, idSponsor, cancellationToken);

            // Validar que el contenido no esté vacío antes de deserializar
            if (string.IsNullOrWhiteSpace(contenidoFinal))
            {
                throw new InvalidOperationException(
                    "El servicio de catálogos retornó una respuesta vacía. " +
                    "Verifique que el servicio 'saludsa-catalogos-api' esté funcionando correctamente.");
            }

            var planesResponse = DeserializarRespuestaPlanes(contenidoFinal, idSponsor, idProducto, idPlan);
            var esPersonaEncontrado = BuscarTipoPlanEnRespuesta(planesResponse, idPlan);

            // Si el POST fue exitoso pero no encontramos el plan, intentar GET sin filtro
            if (!usarGetSinFiltro && !esPersonaEncontrado.HasValue && response.IsSuccessStatusCode)
            {
                _loggerEventGrid.Warning(
                    "No se encontró el plan en la respuesta POST. Intentando GET sin filtro.",
                    new Dictionary<string, string>
                    {
                        { ClavesLogging.IdSponsor, idSponsor.ToString() },
                        { ClavesLogging.IdProducto, idProducto.ToString() },
                        { ClavesLogging.IdPlan, idPlan.ToString() }
                    });
                
                esPersonaEncontrado = await BuscarPlanConGetSinFiltroAsync(
                    httpClient, idSponsor, idProducto, idPlan, cancellationToken);
            }

            // Si encontramos el plan y determinamos su tipo, retornar el resultado
            if (esPersonaEncontrado.HasValue)
            {
                _loggerEventGrid.Info(
                    $"Tipo de plan encontrado en catálogo: {(esPersonaEncontrado.Value ? "PERSONA" : "BIENES")}",
                    new Dictionary<string, string>
                    {
                        { ClavesLogging.IdSponsor, idSponsor.ToString() },
                        { ClavesLogging.IdProducto, idProducto.ToString() },
                        { ClavesLogging.IdPlan, idPlan.ToString() },
                        { ClavesLogging.EsPersona, esPersonaEncontrado.Value.ToString() }
                    });
                
                return esPersonaEncontrado.Value;
            }

            // No se pudo determinar el tipo de plan - lanzar excepción con información detallada
            var mensajeError = $"No se pudo determinar el tipo de plan (persona/bienes) desde el catálogo. " +
                $"IdSponsor: {idSponsor}, IdProducto: {idProducto}, IdPlan: {idPlan}. " +
                $"El plan no se encontró en la respuesta del catálogo o no tiene información de tipo (tipoProducto, plan_product_type_name, tipoCliente). " +
                $"Verifique que el plan existe en el catálogo y que tiene los campos necesarios para determinar si es de tipo PERSONA o BIENES.";
            
            _loggerEventGrid.Error(
                mensajeError,
                null, // Exception
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdProducto, idProducto.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() },
                    { ClavesLogging.ResponseContent, contenidoFinal.Length > 1000 ? string.Concat(contenidoFinal.AsSpan(0, 1000), "...") : contenidoFinal }
                });
            
            throw new InvalidOperationException(mensajeError);
        }
        catch (HttpRequestException httpEx)
        {
            var mensajeError = $"No se pudo determinar el tipo de plan (persona/bienes): El servicio de catálogos no está disponible (HTTP error). " +
                $"IdSponsor: {idSponsor}, IdProducto: {idProducto}, IdPlan: {idPlan}. " +
                $"Error HTTP: {httpEx.Message}";
            
            _loggerEventGrid.Error(
                mensajeError,
                httpEx,
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdProducto, idProducto.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() },
                    { ClavesLogging.HttpError, httpEx.Message }
                });
            
            throw new InvalidOperationException(mensajeError, httpEx);
        }
        catch (TaskCanceledException timeoutEx) when (timeoutEx.InnerException is TimeoutException)
        {
            var mensajeError = $"No se pudo determinar el tipo de plan (persona/bienes): Timeout al consultar servicio de catálogos. " +
                $"IdSponsor: {idSponsor}, IdProducto: {idProducto}, IdPlan: {idPlan}.";
            
            _loggerEventGrid.Error(
                mensajeError,
                timeoutEx,
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdProducto, idProducto.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() }
                });
            
            throw new InvalidOperationException(mensajeError, timeoutEx);
        }
        catch (JsonException jsonEx)
        {
            var mensajeError = $"No se pudo determinar el tipo de plan (persona/bienes): Error al deserializar respuesta JSON del catálogo de planes. " +
                $"IdSponsor: {idSponsor}, IdProducto: {idProducto}, IdPlan: {idPlan}. " +
                $"El servicio de catálogos puede estar retornando un formato JSON inválido.";
            
            _loggerEventGrid.Error(
                mensajeError,
                jsonEx,
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdProducto, idProducto.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() }
                });
            
            throw new InvalidOperationException(mensajeError, jsonEx);
        }
        catch (Exception ex)
        {
            var mensajeError = $"No se pudo determinar el tipo de plan (persona/bienes): Error inesperado. " +
                $"IdSponsor: {idSponsor}, IdProducto: {idProducto}, IdPlan: {idPlan}. " +
                $"Error: {ex.Message}";
            
            _loggerEventGrid.Error(
                mensajeError,
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdProducto, idProducto.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() }
                });
            
            throw new InvalidOperationException(mensajeError, ex);
        }
    }

    /// <summary>
    /// Procesa la respuesta POST del servicio de catálogos para obtener planes
    /// </summary>
    private static async Task<(string responseContent, bool usarGetSinFiltro)> ProcesarRespuestaPostPlanesAsync(
        HttpResponseMessage response,
        CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
        {
            var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
            return (responseContent, false);
        }

        var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
        
        // Si el error es 500 con "No se encontraron resultados", marcar para usar GET sin filtro
        if (EsErrorSinResultados(response, errorContent))
        {
            return (string.Empty, true);
        }

        // Para otros errores, lanzar excepción normalmente
        LanzarExcepcionErrorHttp(response, errorContent);
        return (string.Empty, false); // Nunca se alcanza, pero necesario para compilación
    }

    /// <summary>
    /// Verifica si el error es 500 con mensaje de "No se encontraron resultados"
    /// </summary>
    private static bool EsErrorSinResultados(HttpResponseMessage response, string errorContent)
    {
        return response.StatusCode == System.Net.HttpStatusCode.InternalServerError && 
               errorContent.Contains("No se encontraron resultados", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Lanza una excepción para errores HTTP del servicio de catálogos
    /// </summary>
    private static void LanzarExcepcionErrorHttp(
        HttpResponseMessage response, 
        string errorContent)
    {
        var exception = new InvalidOperationException(
            $"Error al consultar catálogo de planes: HTTP {(int)response.StatusCode}. " +
            $"El servicio de catálogos puede no estar disponible o estar experimentando problemas. " +
            $"Verifique que el servicio 'saludsa-catalogos-api' esté ejecutándose correctamente. " +
            $"Detalles: {errorContent}");
        throw exception;
    }

    /// <summary>
    /// Obtiene el contenido usando GET si es necesario (cuando POST falló)
    /// </summary>
    private static async Task<string> ObtenerContenidoConGetSiEsNecesarioAsync(
        HttpClient httpClient,
        bool usarGetSinFiltro,
        string responseContent,
        long idSponsor,
        CancellationToken cancellationToken)
    {
        if (!usarGetSinFiltro)
        {
            return responseContent;
        }

        var getResponse = await httpClient.GetAsync($"/api/catalogos/v1/catalogo/planes?idSponsor={idSponsor}", cancellationToken);
        
        if (!getResponse.IsSuccessStatusCode)
        {
            var getErrorContent = await getResponse.Content.ReadAsStringAsync(cancellationToken);
            throw new InvalidOperationException(
                $"Error al consultar catálogo de planes: HTTP {(int)getResponse.StatusCode}. " +
                $"El servicio de catálogos puede no estar disponible o estar experimentando problemas. " +
                $"Verifique que el servicio 'saludsa-catalogos-api' esté ejecutándose correctamente. " +
                $"Detalles: {getErrorContent}");
        }
        
        return await getResponse.Content.ReadAsStringAsync(cancellationToken);
    }

    /// <summary>
    /// Deserializa la respuesta JSON del servicio de catálogos
    /// </summary>
    private JsonElement DeserializarRespuestaPlanes(string responseContent, long idSponsor, int idProducto, int idPlan)
    {
        if (string.IsNullOrWhiteSpace(responseContent))
        {
            throw new InvalidOperationException(
                "El servicio de catálogos retornó una respuesta vacía. " +
                "Verifique que el servicio 'saludsa-catalogos-api' esté funcionando correctamente.");
        }

        try
        {
            return JsonSerializer.Deserialize<JsonElement>(responseContent);
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta JSON del catálogo de planes",
                jsonEx,
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdSponsor, idSponsor.ToString() },
                    { ClavesLogging.IdProducto, idProducto.ToString() },
                    { ClavesLogging.IdPlan, idPlan.ToString() },
                    { ClavesLogging.ResponseContent, responseContent.Length > 500 ? string.Concat(responseContent.AsSpan(0, 500), "...") : responseContent }
                });
            throw new InvalidOperationException(
                $"Error al deserializar respuesta del catálogo de planes. " +
                $"El servicio de catálogos puede estar retornando un formato JSON inválido. " +
                $"Verifique que el servicio 'saludsa-catalogos-api' esté funcionando correctamente. " +
                $"Error: {jsonEx.Message}");
        }
    }

    /// <summary>
    /// Busca el tipo de plan en la respuesta JSON
    /// </summary>
    private static bool? BuscarTipoPlanEnRespuesta(JsonElement planesResponse, int idPlan)
    {
        var planesArray = ExtraerArrayPlanes(planesResponse);
        return planesArray.HasValue ? BuscarTipoPlanEnArray(planesArray.Value, idPlan) : null;
    }

    /// <summary>
    /// Busca el plan usando GET sin filtro cuando POST no lo encontró
    /// </summary>
    private async Task<bool?> BuscarPlanConGetSinFiltroAsync(
        HttpClient httpClient,
        long idSponsor,
        int idProducto,
        int idPlan,
        CancellationToken cancellationToken)
    {
        var getResponse = await httpClient.GetAsync($"/api/catalogos/v1/catalogo/planes?idSponsor={idSponsor}", cancellationToken);
        
        if (!getResponse.IsSuccessStatusCode)
        {
            return null;
        }

        var responseContent = await getResponse.Content.ReadAsStringAsync(cancellationToken);
        var planesResponse = DeserializarRespuestaPlanes(responseContent, idSponsor, idProducto, idPlan);
        return BuscarTipoPlanEnRespuesta(planesResponse, idPlan);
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

        // Validar que no se esté pasando un GUID directamente
        if (Guid.TryParse(codigoProvincia, out _))
        {
            return null; // Retornar null para que el código superior maneje el error
        }

        // Si es un número, podría ser directamente el ID de Affinity
        if (int.TryParse(codigoProvincia, out var idAffinityDirecto) && idAffinityDirecto > 0)
        {
            return idAffinityDirecto;
        }

        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                return null;
            }

            var codigoNormalizado = codigoProvincia.Trim().ToUpperInvariant();

            // Iterar sobre la lista de provincias
            // El campo 'id' que viene del catálogo ES el IdAffinity que necesitamos
            // Nota: El JSON puede venir con 'id' como long, pero Affinity espera int en los requests
            return BuscarProvinciaEnLista(respuesta.Datos, codigoNormalizado);
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            _loggerEventGrid.Warning(
                MensajesLogging.ServicioCatalogosNoDisponibleGrpc,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoProvincia, codigoProvincia },
                    { ClavesLogging.StatusCode, rpcEx.StatusCode.ToString() },
                    { ClavesLogging.StatusDetail, rpcEx.Status.Detail ?? string.Empty }
                });
            return null;
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta JSON del catálogo de provincias",
                jsonEx,
                new Dictionary<string, string> { { ClavesLogging.CodigoProvincia, codigoProvincia } });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLogging.ErrorConvertirCodigoProvincia,
                ex,
                new Dictionary<string, string> { { ClavesLogging.CodigoProvincia, codigoProvincia } });
            return null;
        }
    }

    /// <summary>
    /// Busca una provincia en la lista de provincias del catálogo
    /// </summary>
    private static int? BuscarProvinciaEnLista(
        List<AffinityDtos.ProvinciaDto> provincias,
        string codigoNormalizado)
    {
        var provinciasEncontradas = new List<string>();

        foreach (var provincia in provincias)
        {
            var idAffinity = ConvertirIdAffinityLongAInt(provincia.Id);
            if (!idAffinity.HasValue)
            {
                continue;
            }

            AgregarProvinciaParaLogging(provincia, idAffinity.Value, provinciasEncontradas);

            var resultadoPorCodigo = BuscarProvinciaPorCodigo(provincia.Code, codigoNormalizado, idAffinity.Value);
            if (resultadoPorCodigo.HasValue)
            {
                return resultadoPorCodigo.Value;
            }

            var resultadoPorNombre = BuscarProvinciaPorNombre(provincia.Name, codigoNormalizado, idAffinity.Value);
            if (resultadoPorNombre.HasValue)
            {
                return resultadoPorNombre.Value;
            }
        }

        return null;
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

        // Validar que no se esté pasando un GUID directamente
        if (Guid.TryParse(codigoCiudad, out _))
        {
            return null; // Retornar null para que el código superior maneje el error
        }

        // Si es un número, podría ser directamente el ID de Affinity
        if (int.TryParse(codigoCiudad, out var idAffinityDirecto) && idAffinityDirecto > 0)
        {
            return idAffinityDirecto;
        }

        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerCiudadesAsync<AffinityDtos.CiudadDto>(provinciaIdAffinity, cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
                return null;

            var codigoNormalizado = codigoCiudad.Trim().ToUpperInvariant();

            // Buscar por código o nombre
            // Nota: El JSON puede venir con 'id' como long, pero Affinity espera int en los requests
            var resultado = BuscarCiudadEnLista(respuesta.Datos, codigoNormalizado);
            if (resultado.HasValue)
            {
                return resultado.Value;
            }

            return null;
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            _loggerEventGrid.Warning(
                MensajesLogging.ServicioCatalogosNoDisponibleGrpc,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoCiudad, codigoCiudad },
                    { ClavesLogging.ProvinciaIdAffinity, provinciaIdAffinity.ToString() },
                    { ClavesLogging.StatusCode, rpcEx.StatusCode.ToString() },
                    { ClavesLogging.StatusDetail, rpcEx.Status.Detail ?? string.Empty }
                });
            return null;
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error(
                MensajesLogging.ErrorDeserializarJsonCiudades,
                jsonEx,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoCiudad, codigoCiudad },
                    { ClavesLogging.ProvinciaIdAffinity, provinciaIdAffinity.ToString() }
                });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLogging.ErrorConvertirCodigoCiudad,
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoCiudad, codigoCiudad },
                    { ClavesLogging.ProvinciaIdAffinity, provinciaIdAffinity.ToString() }
                });
            return null;
        }
    }

    /// <summary>
    /// Busca una ciudad en la lista de ciudades del catálogo
    /// </summary>
    private static int? BuscarCiudadEnLista(
        List<AffinityDtos.CiudadDto> ciudades,
        string codigoNormalizado)
    {
        var ciudadesEncontradas = new List<string>();

        foreach (var ciudad in ciudades)
        {
            var idValue = ConvertirIdCiudadLongAInt(ciudad.Id);
            if (!idValue.HasValue)
            {
                continue;
            }

            AgregarCiudadParaLogging(ciudad, idValue.Value, ciudadesEncontradas);

            var resultadoPorCodigo = BuscarCiudadPorCodigo(ciudad.Code, codigoNormalizado, idValue.Value);
            if (resultadoPorCodigo.HasValue)
            {
                return resultadoPorCodigo.Value;
            }

            var resultadoPorNombre = BuscarCiudadPorNombre(ciudad.Name, codigoNormalizado, idValue.Value);
            if (resultadoPorNombre.HasValue)
            {
                return resultadoPorNombre.Value;
            }
        }

        return null;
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
                return null;
            }

            var codigoNormalizado = codigoGenero.Trim().ToUpperInvariant();

            // Iterar sobre la lista de géneros
            // El campo 'id' que viene del catálogo ES el IdAffinity que necesitamos
            // Nota: El JSON puede venir con 'id' como long o double, pero Affinity espera int en los requests
            var resultado = BuscarGeneroEnLista(respuesta.Datos, codigoNormalizado);
            if (resultado.HasValue)
            {
                return resultado.Value;
            }

            return null;
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            _loggerEventGrid.Warning(
                MensajesLogging.ServicioCatalogosNoDisponibleGrpc,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoGenero, codigoGenero },
                    { ClavesLogging.StatusCode, rpcEx.StatusCode.ToString() },
                    { ClavesLogging.StatusDetail, rpcEx.Status.Detail ?? string.Empty }
                });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al convertir código de género a ID de Affinity",
                ex,
                new Dictionary<string, string> { { ClavesLogging.CodigoGenero, codigoGenero } });
            return null;
        }
    }

    /// <summary>
    /// Busca un género en la lista de géneros del catálogo
    /// </summary>
    private static int? BuscarGeneroEnLista(
        List<AffinityDtos.GeneroDto> generos,
        string codigoNormalizado)
    {
        foreach (var genero in generos)
        {
            var idAffinity = ConvertirIdGeneroLongAInt(genero.Id);
            if (!idAffinity.HasValue)
            {
                continue;
            }

            var resultadoPorCodigo = BuscarGeneroPorCodigo(genero.Code, codigoNormalizado, idAffinity.Value);
            if (resultadoPorCodigo.HasValue)
            {
                return resultadoPorCodigo.Value;
            }

            var resultadoPorNombre = BuscarGeneroPorNombre(genero.Name, codigoNormalizado, idAffinity.Value);
            if (resultadoPorNombre.HasValue)
            {
                return resultadoPorNombre.Value;
            }
        }

        return null;
    }

    /// <summary>
    /// Convierte el ID de género de long a int, validando el rango
    /// </summary>
    private static int? ConvertirIdGeneroLongAInt(long idGeneroLong)
    {
        if (idGeneroLong > int.MaxValue || idGeneroLong < int.MinValue)
        {
            return null;
        }
        return (int)idGeneroLong;
    }

    /// <summary>
    /// Busca un género por código
    /// </summary>
    private static int? BuscarGeneroPorCodigo(string? codeValue, string codigoNormalizado, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(codeValue))
        {
            return null;
        }

        var codeNormalizadoEncontrado = codeValue.Trim().ToUpperInvariant();
        if (codeNormalizadoEncontrado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idAffinity;
        }

        return null;
    }

    /// <summary>
    /// Busca un género por nombre
    /// </summary>
    private static int? BuscarGeneroPorNombre(string? nameValue, string codigoNormalizado, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(nameValue))
        {
            return null;
        }

        var nameNormalizado = nameValue.Trim().ToUpperInvariant();
        if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return idAffinity;
        }

        return null;
    }





    /// <summary>
    /// Obtiene el IdAffinity del vendedor desde el servicio de usuarios
    /// NOTA: Actualmente no hay método gRPC disponible para obtener usuario por ID con IdAffinity
    /// Se retorna null y se usa un valor por defecto en el request
    /// </summary>
    private static Task<int?> ObtenerIdAffinityVendedorAsync()
    {
        // LIMITACIÓN CONOCIDA: No hay método gRPC disponible para obtener usuario por ID con IdAffinity.
        // El servicio de usuarios no expone este método actualmente. Se retorna null y se usará un valor por defecto (227).
        // Para resolver: Requiere actualización del proto de usuarios para incluir IdAffinity en la respuesta.
        return Task.FromResult<int?>(null);
    }

    /// <summary>
    /// Obtiene el IdAffinity de la zona desde el servicio de usuarios
    /// NOTA: El proto de ZonaRespuestaGrpc no incluye IdAffinity actualmente
    /// Se retorna null y se usa null en el request (campo opcional)
    /// </summary>
    private static Task<int?> ObtenerIdAffinityZonaAsync()
    {
        // LIMITACIÓN CONOCIDA: El proto de ZonaRespuestaGrpc no incluye IdAffinity actualmente.
        // El proto no expone este campo, por lo que se retorna null (el campo zonificacionId es opcional en el request).
        // Para resolver: Requiere actualización del proto de usuarios para incluir IdAffinity en ZonaRespuestaGrpc.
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
            return contactos
                .FirstOrDefault(c => c.Activo && !string.IsNullOrWhiteSpace(c.Correo))?.Correo;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener email desde Contactos",
                ex,
                new Dictionary<string, string> { { ClavesLogging.IdClientes, idClientes.ToString() } });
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
            throw new InvalidOperationException(
                $"No se puede normalizar código de provincia: el valor está vacío o es null. " +
                $"El código de provincia debe ser un GUID válido para buscar en CatalogoDetalles. " +
                $"NO se puede usar 'PIC' como fallback.");
        }

        var codigoNormalizado = idCatProvincia.Trim().ToUpperInvariant();

        // Si es "NO_APLICA", lanzar excepción
        if (codigoNormalizado == ValoresConstantes.NoAplica)
        {
            throw new InvalidOperationException(
                $"No se puede normalizar código de provincia: el valor es 'NO_APLICA'. " +
                $"El código de provincia debe ser un GUID válido para buscar en CatalogoDetalles. " +
                $"NO se puede usar 'PIC' como fallback.");
        }

        // Si viene como "PICH", convertir a código corto "PIC" que es el que está en el catálogo
        if (codigoNormalizado == CodigosProvincia.Pich)
        {
            return CodigosProvincia.Pic;
        }

        // Si viene como nombre completo "PICHINCHA", convertir a código corto "PIC"
        if (codigoNormalizado == CodigosProvincia.Pichincha)
        {
            return CodigosProvincia.Pic;
        }

        // Si ya viene como código válido (PIC, etc.) o es numérico, retornar tal cual
        // El método de conversión buscará por código (code) o nombre (name) en el catálogo de Affinity
        // y retornará el id numérico correspondiente
        return codigoNormalizado;
    }

    /// <summary>
    /// Normaliza el código de género que viene de la base de datos
    /// Convierte códigos de una letra (M/F) a códigos válidos para Affinity
    /// IMPORTANTE: Si es un GUID, NO debe llamarse a este método. El GUID debe manejarse directamente
    /// usando ObtenerIdAffinityGeneroDesdeGuidAsync.
    /// </summary>
    private static string NormalizarCodigoGenero(string? idCatGenero)
    {
        if (string.IsNullOrWhiteSpace(idCatGenero))
        {
            throw new InvalidOperationException(
                $"No se puede normalizar código de género: el valor está vacío o es null. " +
                $"IdCatGenero debe tener un valor válido (M, F, MASCULINO, FEMENINO, o GUID). " +
                $"NO se puede usar 'MASCULINO' como fallback.");
        }

        var codigoNormalizado = idCatGenero.Trim().ToUpperInvariant();

        // Si es un GUID, NO debería llegar aquí - lanzar excepción
        if (Guid.TryParse(codigoNormalizado, out var guidGenero))
        {
            throw new InvalidOperationException(
                $"NormalizarCodigoGenero NO debe recibir un GUID. " +
                $"GUID recibido: {guidGenero}. " +
                $"El GUID debe manejarse directamente usando ObtenerIdAffinityGeneroDesdeGuidAsync. " +
                $"Verifique que PrepararDatosGenero detecte GUIDs correctamente.");
        }

        // Si es un código de una letra, convertir a nombre completo
        if (codigoNormalizado == "M")
        {
            return ValoresGenero.Masculino;
        }
        
        if (codigoNormalizado == "F")
        {
            return "FEMENINO";
        }

        // Si ya viene como "MASCULINO" o "FEMENINO", retornar tal cual
        if (codigoNormalizado == ValoresGenero.Masculino || codigoNormalizado == ValoresGenero.Femenino)
        {
            return codigoNormalizado;
        }

        // Si no coincide con ningún patrón conocido, lanzar excepción
        throw new InvalidOperationException(
            $"No se puede normalizar código de género: '{idCatGenero}' no es un código válido. " +
            $"Valores esperados: 'M', 'F', 'MASCULINO', 'FEMENINO', o un GUID válido. " +
            $"NO se puede usar 'MASCULINO' como fallback.");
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
            return (interviniente.Celular.Trim(), ValoresAdicionales.Cel, 1);
        }

        if (!string.IsNullOrWhiteSpace(interviniente.Telefono))
        {
            return (interviniente.Telefono.Trim(), ValoresAdicionales.Tel, 2);
        }

        throw new InvalidOperationException("No se puede obtener teléfono: el interviniente no tiene celular ni teléfono");
    }

    /// <summary>
    /// Convierte un código de tipo de cuenta a ID de Affinity
    /// Retorna account_type_category_id (no account_type_id) según la estructura del catálogo de Affinity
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
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerTiposCuentaAsync<AffinityDtos.TipoCuentaDto>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                return null;
            }

            var codigoNormalizado = codigoTipoCuenta.Trim().ToUpperInvariant();

            // Iterar sobre la lista de tipos de cuenta
            // El campo que debe usarse para Affinity es account_type_category_id (no account_type_id)
            foreach (var tipoCuenta in respuesta.Datos)
            {
                var resultado = BuscarTipoCuentaEnCatalogo(tipoCuenta, codigoNormalizado);
                if (resultado.HasValue)
                {
                    return resultado.Value;
                }
            }

            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al convertir código de tipo de cuenta a ID de Affinity",
                ex,
                new Dictionary<string, string> { { ClavesLogging.CodigoTipoCuenta, codigoTipoCuenta ?? string.Empty } });
            return null;
        }
    }

    /// <summary>
    /// Busca un tipo de cuenta en el catálogo por código, nombre o ID
    /// </summary>
    private static int? BuscarTipoCuentaEnCatalogo(
        AffinityDtos.TipoCuentaDto tipoCuenta,
        string codigoNormalizado)
    {
        var accountTypeCode = tipoCuenta.AccountTypeCode;
        var accountTypeName = tipoCuenta.AccountTypeName;
        var accountTypeCategoryIdLong = tipoCuenta.AccountTypeCategoryId;
        var accountTypeIdLong = tipoCuenta.AccountTypeId;

        // Convertir long a int (los IDs de Affinity normalmente caben en int)
        if (accountTypeCategoryIdLong > int.MaxValue || accountTypeCategoryIdLong < int.MinValue)
        {
            return null;
        }

        var accountTypeCategoryId = (int)accountTypeCategoryIdLong;

        // Buscar por código (account_type_code)
        var resultadoPorCodigo = BuscarTipoCuentaPorCodigo(
            accountTypeCode, codigoNormalizado, accountTypeCategoryId);
        if (resultadoPorCodigo.HasValue)
        {
            return resultadoPorCodigo.Value;
        }

        // Buscar por nombre (account_type_name)
        var resultadoPorNombre = BuscarTipoCuentaPorNombre(
            accountTypeName, codigoNormalizado, accountTypeCategoryId);
        if (resultadoPorNombre.HasValue)
        {
            return resultadoPorNombre.Value;
        }

        // Buscar por account_type_id como string
        if (codigoNormalizado == accountTypeIdLong.ToString())
        {
            return accountTypeCategoryId;
        }

        return null;
    }

    /// <summary>
    /// Busca tipo de cuenta por código
    /// </summary>
    private static int? BuscarTipoCuentaPorCodigo(
        string? accountTypeCode,
        string codigoNormalizado,
        int accountTypeCategoryId)
    {
        if (string.IsNullOrWhiteSpace(accountTypeCode))
        {
            return null;
        }

        var codeNormalizadoEncontrado = accountTypeCode.Trim().ToUpperInvariant();
        if (codeNormalizadoEncontrado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return accountTypeCategoryId;
        }

        return null;
    }

    /// <summary>
    /// Busca tipo de cuenta por nombre
    /// </summary>
    private static int? BuscarTipoCuentaPorNombre(
        string? accountTypeName,
        string codigoNormalizado,
        int accountTypeCategoryId)
    {
        if (string.IsNullOrWhiteSpace(accountTypeName))
        {
            return null;
        }

        var nameNormalizado = accountTypeName.Trim().ToUpperInvariant();
        if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            return accountTypeCategoryId;
        }

        return null;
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
            var tiposIdentificacion = await ObtenerTiposIdentificacionDesdeCatalogoAsync(cancellationToken);
            if (tiposIdentificacion == null)
            {
                return null;
            }

            return BuscarCodigoIdentificacionEnLista(tiposIdentificacion, codigoTipoIdentificacion);
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            LogWarningServicioNoDisponible(codigoTipoIdentificacion, rpcEx);
            return null;
        }
        catch (JsonException jsonEx)
        {
            LogErrorDeserializacion(codigoTipoIdentificacion, jsonEx);
            return null;
        }
        catch (Exception ex)
        {
            LogErrorObtenerCodigo(codigoTipoIdentificacion, ex);
            return null;
        }
    }

    /// <summary>
    /// Obtiene la lista de tipos de identificación desde el catálogo
    /// </summary>
    private async Task<List<JsonElement>?> ObtenerTiposIdentificacionDesdeCatalogoAsync(CancellationToken cancellationToken)
    {
        var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerTiposIdentificacionAsync<JsonElement>(cancellationToken);
        
        if (!respuesta.Exito || respuesta.Datos == null)
        {
            return null;
        }
        
        return respuesta.Datos;
    }

    /// <summary>
    /// Busca el código de identificación en la lista de tipos de identificación
    /// </summary>
    private static string? BuscarCodigoIdentificacionEnLista(List<JsonElement> tiposIdentificacion, string codigoBuscado)
    {
        foreach (var tipoIdentificacion in tiposIdentificacion)
        {
            var codigoEncontrado = BuscarPorCodigo(tipoIdentificacion, codigoBuscado) 
                                   ?? BuscarPorNombre(tipoIdentificacion, codigoBuscado);
            if (codigoEncontrado != null)
            {
                return codigoEncontrado;
            }
        }
        
        return null;
    }

    /// <summary>
    /// Busca el código de identificación por código
    /// </summary>
    private static string? BuscarPorCodigo(JsonElement tipoIdentificacion, string codigoBuscado)
    {
        if (!tipoIdentificacion.TryGetProperty(ClavesJson.Code, out var codeElement))
        {
            return null;
        }
        
        var codeValue = codeElement.GetString();
        return codeValue?.Equals(codigoBuscado, StringComparison.OrdinalIgnoreCase) == true 
            ? codeValue 
            : null;
    }

    /// <summary>
    /// Busca el código de identificación por nombre
    /// </summary>
    private static string? BuscarPorNombre(JsonElement tipoIdentificacion, string codigoBuscado)
    {
        if (!tipoIdentificacion.TryGetProperty(ClavesJson.Name, out var nameElement))
        {
            return null;
        }
        
        var nameValue = nameElement.GetString();
        if (nameValue?.Equals(codigoBuscado, StringComparison.OrdinalIgnoreCase) != true)
        {
            return null;
        }
        
        // Si encontramos por nombre, retornar el código
        if (tipoIdentificacion.TryGetProperty(ClavesJson.Code, out var codeFromName))
        {
            return codeFromName.GetString();
        }
        
        return null;
    }

    /// <summary>
    /// Registra un warning cuando el servicio de catálogos no está disponible
    /// </summary>
    private void LogWarningServicioNoDisponible(string? codigoTipoIdentificacion, RpcException rpcEx)
    {
        _loggerEventGrid.Warning(
            MensajesLogging.ServicioCatalogosNoDisponibleGrpc,
            new Dictionary<string, string>
            {
                { ClavesLogging.CodigoTipoIdentificacion, codigoTipoIdentificacion ?? string.Empty },
                { ClavesLogging.StatusCode, rpcEx.StatusCode.ToString() },
                { ClavesLogging.StatusDetail, rpcEx.Status.Detail ?? string.Empty }
            });
    }

    /// <summary>
    /// Registra un error al deserializar JSON
    /// </summary>
    private void LogErrorDeserializacion(string? codigoTipoIdentificacion, JsonException jsonEx)
    {
        _loggerEventGrid.Error(
            MensajesLogging.ErrorDeserializarJsonTiposIdentificacion,
            jsonEx,
            new Dictionary<string, string> { { ClavesLogging.CodigoTipoIdentificacion, codigoTipoIdentificacion ?? string.Empty } });
    }

    /// <summary>
    /// Registra un error al obtener código de identificación
    /// </summary>
    private void LogErrorObtenerCodigo(string? codigoTipoIdentificacion, Exception ex)
    {
        _loggerEventGrid.Error(
            MensajesLogging.ErrorObtenerCodigoIdentificacion,
            ex,
            new Dictionary<string, string> { { ClavesLogging.CodigoTipoIdentificacion, codigoTipoIdentificacion ?? string.Empty } });
    }

    /// <summary>
    /// Registra una persona en Affinity y retorna el número de certificado y el id de contrato
    /// </summary>
    private async Task<(string? NumeroCertificado, long? VentaId)> RegistrarPersonaEnAffinityAsync(
        Venta venta,
        DatosCliente datosTitular,
        Interviniente? intervinienteFacturacion,
        Cliente? clienteTitular,
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken)
    {
        try
        {
            var intervinienteTitular = await ObtenerIntervinienteTitularAsync(
                intervinienteFacturacion, clienteTitular, cancellationToken);
            
            var (codigoProvincia, codigoCiudad) = await PrepararDatosUbicacionAsync(
                intervinienteTitular, cancellationToken);
            
            var codigoGenero = PrepararDatosGenero(clienteTitular);
            
            var (provinciaIdAffinity, ciudadIdAffinity, generoIdAffinity) = await ConvertirCodigosAIdsAffinityAsync(
                codigoProvincia, codigoCiudad, codigoGenero, cancellationToken);
            
            var (vendedorIdAffinity, zonificacionIdAffinity) = await ObtenerIdsVendedorYZonaAsync();
            
            var (telefono, tipoTelefonoAcronimo, email) = await PrepararDatosContactoAsync(
                intervinienteTitular, intervinienteFacturacion, venta, cancellationToken);
            
            var (_, numeroCuenta, tipoCuentaIdAffinity) = await PrepararDatosMetodoPagoAsync(
                metodoPagoActivo, cancellationToken);
            
            ValidarDatosRequeridosPersona(datosTitular);
            
            
            var datosUbicacion = new DatosUbicacionAffinity(provinciaIdAffinity, ciudadIdAffinity);
            var datosContacto = new DatosContactoAffinity(telefono, tipoTelefonoAcronimo, email);
            var datosMetodoPago = new DatosMetodoPagoAffinity(tipoCuentaIdAffinity, numeroCuenta);
            var datosVendedorZona = new DatosVendedorZonaAffinity(vendedorIdAffinity, zonificacionIdAffinity);
            
            var datosRequest = new DatosRequestRegistrarPersona(
                datosTitular, generoIdAffinity, datosUbicacion, datosVendedorZona,
                intervinienteTitular, datosContacto, venta.IdPlan, datosMetodoPago);
            var registrarPersonaRequest = ConstruirRequestRegistrarPersona(datosRequest);
            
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
                    { ClavesLogging.IdVentas, venta.IdVentas.ToString() },
                    { ClavesLogging.IdPlan, venta.IdPlan.ToString() }
                });
            throw;
        }
    }

    /// <summary>
    /// Obtiene el interviniente titular desde el cliente titular
    /// IMPORTANTE: Para business_name (RazonSocial) siempre se debe usar el interviniente del titular,
    /// no el de facturación, ya que pueden ser diferentes personas/empresas
    /// </summary>
    private async Task<Interviniente> ObtenerIntervinienteTitularAsync(
        Interviniente? intervinienteFacturacion,
        Cliente? clienteTitular,
        CancellationToken cancellationToken)
    {
        // Siempre obtener el interviniente del cliente titular para business_name (RazonSocial)
        // No usar intervinienteFacturacion porque puede ser diferente del titular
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
    /// Si IdCatProvincia/IdCatCiudad son GUIDs, los retorna como GUIDs para obtener directamente CodigoAffinity
    /// </summary>
    private async Task<(string codigoProvincia, string codigoCiudad)> PrepararDatosUbicacionAsync(
        Interviniente intervinienteTitular,
        CancellationToken cancellationToken)
    {
        string codigoProvincia;
        
        // Si es un GUID, retornarlo como GUID para obtener directamente CodigoAffinity
        if (!string.IsNullOrWhiteSpace(intervinienteTitular.IdCatProvincia) &&
            Guid.TryParse(intervinienteTitular.IdCatProvincia, out _))
        {
            codigoProvincia = intervinienteTitular.IdCatProvincia;
        }
        else
        {
            // Si es código, convertir normalmente
            codigoProvincia = await ConvertirCodigoProvinciaDesdeOriginalAsync(
                intervinienteTitular.IdCatProvincia, cancellationToken);
        }
        
        string codigoCiudad;
        
        // Si es un GUID, retornarlo como GUID para obtener directamente CodigoAffinity
        if (!string.IsNullOrWhiteSpace(intervinienteTitular.IdCatCiudad) &&
            Guid.TryParse(intervinienteTitular.IdCatCiudad, out _))
        {
            codigoCiudad = intervinienteTitular.IdCatCiudad;
        }
        else
        {
            // Si es código, convertir normalmente
            codigoCiudad = await ConvertirCodigoCiudadDesdeOriginalAsync(
                intervinienteTitular.IdCatCiudad, cancellationToken);
        }
        
        // Solo aplicar validaciones y fallbacks si no son GUIDs
        if (!Guid.TryParse(codigoProvincia, out _) && !Guid.TryParse(codigoCiudad, out _))
        {
            AplicarValidacionesYFallbacksUbicacion(ref codigoProvincia, ref codigoCiudad);
        }
        
        return (codigoProvincia, codigoCiudad);
    }

    /// <summary>
    /// Convierte un código de provincia original a código de Affinity
    /// </summary>
    private async Task<string> ConvertirCodigoProvinciaDesdeOriginalAsync(
        string? codigoProvinciaOriginal,
        CancellationToken cancellationToken)
    {
        if (Guid.TryParse(codigoProvinciaOriginal, out var guidProvincia))
        {
            return await ConvertirProvinciaDesdeGuidAsync(guidProvincia, cancellationToken);
        }
        
        if (int.TryParse(codigoProvinciaOriginal, out var idNumerico))
        {
            return await ConvertirProvinciaDesdeIdNumericoAsync(idNumerico, cancellationToken);
        }
        
        return NormalizarCodigoProvincia(codigoProvinciaOriginal);
    }

    /// <summary>
    /// Convierte un código de ciudad original a código de Affinity
    /// </summary>
    private async Task<string> ConvertirCodigoCiudadDesdeOriginalAsync(
        string? codigoCiudadOriginal,
        CancellationToken cancellationToken)
    {
        if (Guid.TryParse(codigoCiudadOriginal, out var guidCiudad))
        {
            return await ConvertirCiudadDesdeGuidAsync(guidCiudad, cancellationToken);
        }
        
        if (!string.IsNullOrWhiteSpace(codigoCiudadOriginal) && 
            int.TryParse(codigoCiudadOriginal, out var idNumericoCiudad))
        {
            return await ConvertirCiudadDesdeIdNumericoAsync(idNumericoCiudad, cancellationToken);
        }
        
        return codigoCiudadOriginal ?? string.Empty;
    }

    /// <summary>
    /// Convierte una provincia desde GUID a código de Affinity
    /// IMPORTANTE: CodigoAffinity DEBE ser numérico (el ID de Affinity directamente).
    /// Si está vacío o no es numérico, lanza una excepción.
    /// NO retorna "PIC" como fallback porque ese código debe obtenerse directamente desde CatalogoDetalles.
    /// </summary>
    private async Task<string> ConvertirProvinciaDesdeGuidAsync(
        Guid guidProvincia,
        CancellationToken cancellationToken)
    {
        var codigoAffinity = await ObtenerCodigoAffinityDesdeGuidAsync(guidProvincia, CodigoCatalogoProvincias, cancellationToken);
        
        if (string.IsNullOrWhiteSpace(codigoAffinity))
        {
            throw new InvalidOperationException(
                $"No se pudo obtener CodigoAffinity para la provincia desde CatalogoDetalles. " +
                $"GUID: {guidProvincia}. " +
                $"Verifique que el catálogo 'PROVINCIAS' tenga un registro con este GUID y que tenga CodigoAffinity configurado. " +
                $"El CodigoAffinity debe obtenerse directamente desde CatalogoDetalles, NO usar 'PIC' como fallback.");
        }
        
        // CodigoAffinity DEBE ser numérico (el ID de Affinity directamente)
        // Si no es numérico, lanzar excepción en lugar de normalizar
        if (!int.TryParse(codigoAffinity, out _))
        {
            throw new InvalidOperationException(
                $"El CodigoAffinity de la provincia no es numérico: '{codigoAffinity}'. " +
                $"GUID: {guidProvincia}. " +
                $"El CodigoAffinity en CatalogoDetalles debe ser el ID de Affinity directamente (número), no un código como 'PIC'. " +
                $"Verifique que el registro en CatalogoDetalles tenga el ID numérico de Affinity en el campo CodigoAffinity.");
        }
        
        // Retornar el CodigoAffinity tal cual (ya es numérico y es el ID de Affinity)
        return codigoAffinity;
    }

    /// <summary>
    /// Convierte una provincia desde ID numérico a código de Affinity
    /// </summary>
    private async Task<string> ConvertirProvinciaDesdeIdNumericoAsync(
        int idNumerico,
        CancellationToken cancellationToken)
    {
        var codigoAffinity = await ObtenerCodigoAffinityDesdeIdNumericoAsync(idNumerico, CodigoCatalogoProvincias, cancellationToken);
        
        if (string.IsNullOrWhiteSpace(codigoAffinity))
        {
            return idNumerico.ToString();
        }
        
        return ProcesarCodigoAffinity(codigoAffinity, NormalizarCodigoProvincia);
    }

    /// <summary>
    /// Convierte una ciudad desde GUID a código de Affinity
    /// </summary>
    private async Task<string> ConvertirCiudadDesdeGuidAsync(
        Guid guidCiudad,
        CancellationToken cancellationToken)
    {
        var codigoAffinityCiudad = await ObtenerCodigoAffinityDesdeGuidAsync(guidCiudad, CodigoCatalogoCiudades, cancellationToken);
        
        return string.IsNullOrWhiteSpace(codigoAffinityCiudad) 
            ? string.Empty 
            : codigoAffinityCiudad;
    }

    /// <summary>
    /// Convierte una ciudad desde ID numérico a código de Affinity
    /// </summary>
    private async Task<string> ConvertirCiudadDesdeIdNumericoAsync(
        int idNumericoCiudad,
        CancellationToken cancellationToken)
    {
        var codigoAffinityCiudad = await ObtenerCodigoAffinityDesdeIdNumericoAsync(idNumericoCiudad, CodigoCatalogoCiudades, cancellationToken);
        
        return string.IsNullOrWhiteSpace(codigoAffinityCiudad) 
            ? idNumericoCiudad.ToString() 
            : codigoAffinityCiudad;
    }

    /// <summary>
    /// Procesa un código de Affinity: si es número lo retorna, si no aplica la función de normalización
    /// </summary>
    private static string ProcesarCodigoAffinity(string codigoAffinity, Func<string, string> normalizar)
    {
        return int.TryParse(codigoAffinity, out _) 
            ? codigoAffinity 
            : normalizar(codigoAffinity);
    }

    /// <summary>
    /// Aplica validaciones y fallbacks para códigos de ubicación
    /// </summary>
    private static void AplicarValidacionesYFallbacksUbicacion(ref string codigoProvincia, ref string codigoCiudad)
    {
        // Validación y fallback para Pichincha
        if (codigoProvincia == CodigosProvincia.Pic && 
            (string.IsNullOrWhiteSpace(codigoCiudad) || 
             codigoCiudad.Equals(ValoresConstantes.NoAplica, StringComparison.OrdinalIgnoreCase)))
        {
            codigoCiudad = "QUITO";
        }
        
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            throw new InvalidOperationException("No se puede registrar: la ciudad del interviniente es requerida");
        }
    }

    /// <summary>
    /// Prepara y normaliza los datos de género
    /// </summary>
    private static string PrepararDatosGenero(Cliente? clienteTitular)
    {
        var codigoGeneroOriginal = clienteTitular?.IdCatGenero;
        
        // Si es un GUID, retornarlo como GUID para obtener directamente CodigoAffinity desde CatalogoDetalles
        if (!string.IsNullOrWhiteSpace(codigoGeneroOriginal) &&
            Guid.TryParse(codigoGeneroOriginal, out _))
        {
            return codigoGeneroOriginal; // Retornar GUID para que se maneje en ConvertirCodigosAIdsAffinityAsync
        }
        
        // Si no es GUID, normalizar normalmente
        var codigoGenero = NormalizarCodigoGenero(codigoGeneroOriginal);
        
        return codigoGenero;
    }

    /// <summary>
    /// Obtiene el CodigoAffinity desde un GUID de IdCatalogoDetalles consultando el catálogo completo
    /// </summary>
    private async Task<string?> ObtenerCodigoAffinityDesdeGuidAsync(
        Guid idCatalogoDetalles,
        string codigoCatalogo,
        CancellationToken cancellationToken)
    {
        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
                codigoCatalogo,
                idEmpresa: null,
                cancellationToken);

            if (!respuesta.Exito || string.IsNullOrWhiteSpace(respuesta.DatosJson))
            {
                return null;
            }

            // Deserializar el catálogo completo
            var catalogoCompleto = JsonSerializer.Deserialize<SaludSa.Compartido.Grpc.Contratos.CatalogoCompletoDto>(
                respuesta.DatosJson,
                JsonSerializerOptionsCaseInsensitive);

            if (catalogoCompleto?.Detalles == null || catalogoCompleto.Detalles.Count == 0)
            {
                return null;
            }

            // Buscar el detalle que coincida con el GUID
            var detalle = catalogoCompleto.Detalles.FirstOrDefault(d => 
                d.IdCatalogoDetalles == idCatalogoDetalles && d.Activo);

            if (detalle == null)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(detalle.CodigoAffinity))
            {
                return null;
            }

            return detalle.CodigoAffinity;
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error(
                $"Error al deserializar respuesta del catálogo '{codigoCatalogo}'",
                jsonEx,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoCatalogo, codigoCatalogo },
                    { ClavesLogging.IdCatalogoDetalles, idCatalogoDetalles.ToString() }
                });
            return null;
        }
        catch (RpcException rpcEx)
        {
            _loggerEventGrid.Error(
                $"Error gRPC al obtener catálogo '{codigoCatalogo}'",
                rpcEx,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoCatalogo, codigoCatalogo },
                    { ClavesLogging.IdCatalogoDetalles, idCatalogoDetalles.ToString() },
                    { ClavesLogging.StatusCode, rpcEx.StatusCode.ToString() },
                    { ClavesLogging.StatusDetail, rpcEx.Status.Detail ?? ValoresAdicionales.Null }
                });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"Error inesperado al obtener CodigoAffinity desde GUID",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoCatalogo, codigoCatalogo },
                    { ClavesLogging.IdCatalogoDetalles, idCatalogoDetalles.ToString() }
                });
            return null;
        }
    }

    /// <summary>
    /// Obtiene el CodigoAffinity desde un ID numérico consultando el catálogo completo
    /// Busca en el catálogo por el código que coincida con el ID numérico
    /// </summary>
    private async Task<string?> ObtenerCodigoAffinityDesdeIdNumericoAsync(
        int idNumerico,
        string codigoCatalogo,
        CancellationToken cancellationToken)
    {
        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerCatalogoPorCodigoAsync(
                codigoCatalogo,
                idEmpresa: null,
                cancellationToken);

            if (!respuesta.Exito || string.IsNullOrWhiteSpace(respuesta.DatosJson))
            {
                return null;
            }

            // Deserializar el catálogo completo
            var catalogoCompleto = JsonSerializer.Deserialize<SaludSa.Compartido.Grpc.Contratos.CatalogoCompletoDto>(
                respuesta.DatosJson,
                JsonSerializerOptionsCaseInsensitive);

            if (catalogoCompleto?.Detalles == null || catalogoCompleto.Detalles.Count == 0)
            {
                return null;
            }

            // Buscar el detalle que tenga el código que coincida con el ID numérico
            // El código puede ser el ID numérico como string
            var detalle = catalogoCompleto.Detalles.FirstOrDefault(d => 
                d.Activo && (d.Codigo == idNumerico.ToString() || d.Codigo == idNumerico.ToString("D")));

            if (detalle == null)
            {
                return null;
            }

            if (string.IsNullOrWhiteSpace(detalle.CodigoAffinity))
            {
                return null;
            }

            return detalle.CodigoAffinity;
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error(
                $"Error al deserializar respuesta del catálogo '{codigoCatalogo}' para ID numérico",
                jsonEx,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoCatalogo, codigoCatalogo },
                    { ClavesLogging.IdNumerico, idNumerico.ToString() }
                });
            return null;
        }
        catch (RpcException rpcEx)
        {
            _loggerEventGrid.Error(
                $"Error gRPC al obtener catálogo '{codigoCatalogo}' para ID numérico",
                rpcEx,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoCatalogo, codigoCatalogo },
                    { ClavesLogging.IdNumerico, idNumerico.ToString() },
                    { ClavesLogging.StatusCode, rpcEx.StatusCode.ToString() },
                    { ClavesLogging.StatusDetail, rpcEx.Status.Detail ?? ValoresAdicionales.Null }
                });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                $"Error inesperado al obtener CodigoAffinity desde ID numérico",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoCatalogo, codigoCatalogo },
                    { ClavesLogging.IdNumerico, idNumerico.ToString() }
                });
            return null;
        }
    }

    /// <summary>
    /// Convierte códigos de catálogo a IDs de Affinity desde los catálogos de Affinity
    /// Si codigoProvincia/codigoCiudad son GUIDs, obtiene directamente CodigoAffinity desde CatalogoDetalles
    /// </summary>
    private async Task<(int provinciaId, int ciudadId, int generoId)> ConvertirCodigosAIdsAffinityAsync(
        string codigoProvincia,
        string codigoCiudad,
        string codigoGenero,
        CancellationToken cancellationToken)
    {
        int? provinciaId;
        
        // Si es un GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
        if (Guid.TryParse(codigoProvincia, out var guidProvincia))
        {
            provinciaId = await ObtenerIdAffinityProvinciaDesdeGuidAsync(guidProvincia, cancellationToken);
        }
        else
        {
            // Si es código, buscar en el catálogo de Affinity
            provinciaId = await ConvertirCodigoProvinciaAIdAffinityAsync(codigoProvincia, cancellationToken);
        }
        
        ValidarConversionExitosa(provinciaId, codigoProvincia, "provincia");

        int? ciudadId;
        
        // Si es un GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
        if (Guid.TryParse(codigoCiudad, out var guidCiudad))
        {
            ciudadId = await ObtenerIdAffinityCiudadDesdeGuidAsync(guidCiudad, cancellationToken);
        }
        else
        {
            // Si es código, buscar en el catálogo de Affinity
            ciudadId = await ConvertirCodigoCiudadAIdAffinityAsync(codigoCiudad, provinciaId.Value, cancellationToken);
        }
        
        ValidarConversionExitosa(ciudadId, codigoCiudad, "ciudad");

        int? generoId;
        
        // Si es un GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
        if (Guid.TryParse(codigoGenero, out var guidGenero))
        {
            generoId = await ObtenerIdAffinityGeneroDesdeGuidAsync(guidGenero, cancellationToken);
        }
        else
        {
            // Si es código, buscar en el catálogo de Affinity
            generoId = await ConvertirCodigoGeneroAIdAffinityAsync(codigoGenero, cancellationToken);
        }
        
        ValidarConversionExitosa(generoId, codigoGenero, "género");

        return (provinciaId.Value, ciudadId.Value, generoId.Value);
    }

    /// <summary>
    /// Valida que la conversión de código a ID de Affinity haya sido exitosa
    /// </summary>
    private static void ValidarConversionExitosa(int? idNullable, string codigo, string tipo)
    {
        if (!idNullable.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo convertir el código de {tipo} '{codigo}' a ID de Affinity. " +
                $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.");
        }
    }

    /// <summary>
    /// Obtiene los IDs de vendedor y zona de Affinity
    /// </summary>
    private static async Task<(int vendedorId, int? zonificacionId)> ObtenerIdsVendedorYZonaAsync()
    {
        var vendedorIdNullable = await ObtenerIdAffinityVendedorAsync();
        var vendedorId = vendedorIdNullable ?? ObtenerVendedorIdConFallback();

        var zonificacionId = await ObtenerIdAffinityZonaAsync();
        return (vendedorId, zonificacionId);
    }

    /// <summary>
    /// Obtiene el ID del vendedor con fallback si no se pudo obtener desde el servicio
    /// </summary>
    private static int ObtenerVendedorIdConFallback()
    {
        return ValoresAdicionales.VendedorIdAffinityFallback;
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
            email = ValoresAdicionales.EmailFallback;
        }
        
        return (telefono, tipoTelefonoAcronimo, email);
    }

    /// <summary>
    /// Prepara los datos del método de pago y convierte tipo de cuenta a ID de Affinity
    /// Si IdAffinity viene en el JSON, lo usa directamente; de lo contrario, convierte el código de tipo de cuenta
    /// </summary>
    private async Task<(string? tipoCuenta, string numeroCuenta, int tipoCuentaId)> PrepararDatosMetodoPagoAsync(
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken)
    {
        var (_, tipoCuenta, numeroCuenta, idAffinityDelJson) = ExtraerDatosMetodoPago(metodoPagoActivo);
        
        if (string.IsNullOrWhiteSpace(numeroCuenta))
        {
            throw new InvalidOperationException("No se puede registrar: el número de cuenta es requerido");
        }

        int tipoCuentaId;
        
        // Si IdAffinity viene en el JSON, usarlo directamente
        if (idAffinityDelJson.HasValue)
        {
            tipoCuentaId = idAffinityDelJson.Value;
        }
        else
        {
            // Fallback: convertir código de tipo de cuenta a ID de Affinity
            var tipoCuentaIdNullable = await ConvertirCodigoTipoCuentaAIdAffinityAsync(tipoCuenta, cancellationToken);
            if (!tipoCuentaIdNullable.HasValue)
            {
                throw new InvalidOperationException($"No se pudo convertir el código de tipo de cuenta '{tipoCuenta}' a ID de Affinity");
            }
            tipoCuentaId = tipoCuentaIdNullable.Value;
        }
        
        return (tipoCuenta, numeroCuenta, tipoCuentaId);
    }

    /// <summary>
    /// Valida que todos los datos requeridos para registrar persona estén presentes
    /// </summary>
    private static void ValidarDatosRequeridosPersona(
        DatosCliente datosTitular)
    {
        // La dirección se maneja en ConstruirRequestRegistrarPersona con valor por defecto si está vacía
        
        if (!datosTitular.FechaNacimiento.HasValue)
        {
            throw new InvalidOperationException("No se puede registrar persona: la fecha de nacimiento es requerida");
        }
    }


    /// <summary>
    /// Construye el request para registrar persona en Affinity
    /// </summary>
    private static object ConstruirRequestRegistrarPersona(DatosRequestRegistrarPersona datos)
    {
        // Obtener dirección del interviniente, usar string vacío si está vacía
        var direccion = datos.IntervinienteTitular.Direccion ?? string.Empty;

        return new
        {
            codigoIdentificacion = datos.DatosTitular.TipoIdentificacion ?? "CED",
            identificacion = datos.DatosTitular.NumeroIdentificacion ?? string.Empty,
            nombre = datos.DatosTitular.Nombres ?? string.Empty,
            apellido = datos.DatosTitular.Apellidos ?? string.Empty,
            generoId = datos.GeneroId,
            fechaNacimiento = datos.DatosTitular.FechaNacimiento!.Value.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            provinciaId = datos.DatosUbicacion.ProvinciaId,
            vendedorId = datos.DatosVendedorZona.VendedorId,
            zonificacionId = datos.DatosVendedorZona.ZonificacionId,
            ciudadId = datos.DatosUbicacion.CiudadId,
            direccion = direccion,
            telefono = datos.DatosContacto.Telefono,
            tipoTelefonoAcronimo = datos.DatosContacto.TipoTelefonoAcronimo,
            email = datos.DatosContacto.Email,
            detallePlanId = datos.IdPlan,
            tipoCuentaId = datos.DatosMetodoPago.TipoCuentaId,
            numeroCuenta = datos.DatosMetodoPago.NumeroCuenta,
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
        var content = new StringContent(jsonBody, Encoding.UTF8, ValoresConstantes.ApplicationJson);
        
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

        if (respuesta.TryGetProperty(ClavesJson.Datos, out var datosElement))
        {
            numeroCertificado = datosElement.TryGetProperty(ClavesJson.NumeroCertificado, out var certElement)
                ? certElement.GetString()
                : null;
            ventaId = datosElement.TryGetProperty(ClavesJson.VentaId, out var ventaIdElement)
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
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken)
    {
        try
        {
            ValidarConfiguracionCatalogos();
            var intervinienteTitular = await ObtenerIntervinienteTitularAsync(
                intervinienteFacturacion, clienteTitular, cancellationToken);
            var inmueble = await ObtenerInmuebleDeVentaAsync(venta.IdVentas, cancellationToken);
            
            // Obtener IDs de Affinity directamente desde los GUIDs del inmueble usando CodigoAffinity
            var (provinciaIdAffinity, ciudadIdAffinity) = await ObtenerIdsAffinityDesdeInmuebleAsync(
                inmueble, cancellationToken);
            var vendedorIdAffinity = await ObtenerVendedorIdAffinityConFallbackAsync();
            var (telefono, tipoTelefonoId) = ObtenerDatosTelefonoParaBienes(intervinienteTitular);
            var email = await ObtenerEmailConFallbackAsync(
                intervinienteTitular, intervinienteFacturacion, venta.IdClienteTipoTitular, cancellationToken);
            var direccion = ConstruirDireccionDesdeInmueble(inmueble);
            var (_, numeroCuenta, tipoCuentaIdAffinity) = await PrepararDatosMetodoPagoParaBienesAsync(
                metodoPagoActivo, cancellationToken);
            var codigoIdentificacion = await ObtenerCodigoIdentificacionConFallbackAsync(
                datosTitular.TipoIdentificacion, cancellationToken);
            var (tieneCoberturaEstructura, estructuraId, nombreNegocio) = DeterminarCoberturasYBienes(inmueble, intervinienteTitular);
            var tieneCoberturaContenido = true; // Por defecto, los bienes tienen cobertura de contenido

            // Preparar datos de facturación si existe interviniente de facturación
            var datosFacturacion = intervinienteFacturacion != null
                ? await PrepararDatosFacturacionAsync(intervinienteFacturacion, cancellationToken)
                : null;

            var catalogosBaseUrl = _configuration[ValoresConstantes.CatalogosApiBaseUrl]!;
            var datosRequest = new DatosRequestRegistrarPropiedad(
                datosTitular, venta, provinciaIdAffinity, ciudadIdAffinity, vendedorIdAffinity,
                tipoCuentaIdAffinity, tieneCoberturaContenido, tieneCoberturaEstructura,
                estructuraId, nombreNegocio, direccion, email, telefono, tipoTelefonoId,
                inmueble, codigoIdentificacion, datosFacturacion, numeroCuenta);
            var registrarPropiedadRequest = ConstruirRequestRegistrarPropiedad(datosRequest);

            return await EnviarRegistroPropiedadAsync(
                registrarPropiedadRequest, catalogosBaseUrl, cancellationToken);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al registrar propiedad en Affinity",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdVentas, venta.IdVentas.ToString() },
                    { ClavesLogging.IdPlan, venta.IdPlan.ToString() }
                });
            throw;
        }
    }

    /// <summary>
    /// Valida que la configuración de catálogos esté disponible
    /// </summary>
    private void ValidarConfiguracionCatalogos()
    {
        var catalogosBaseUrl = _configuration[ValoresConstantes.CatalogosApiBaseUrl];
        if (string.IsNullOrWhiteSpace(catalogosBaseUrl))
        {
            throw new InvalidOperationException("La configuración 'CatalogosApi:BaseUrl' no está definida");
        }
    }

    /// <summary>
    /// Obtiene el inmueble de la venta
    /// </summary>
    private async Task<Inmueble> ObtenerInmuebleDeVentaAsync(
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        var inmuebles = await _repositorios.InmuebleRepositorio.ObtenerTodosPorIdVentasAsync(
            idVentas, cancellationToken);
        
        if (inmuebles == null || inmuebles.Count == 0)
        {
            throw new InvalidOperationException(
                $"No se puede registrar propiedad: no se encontraron inmuebles para la venta {idVentas}. " +
                $"Los datos de dirección del bien deben venir de la tabla Ventas.Inmuebles.");
        }

        return inmuebles.FirstOrDefault(i => i.Activo) ?? inmuebles[0];
    }

    /// <summary>
    /// Verifica si una venta tiene inmuebles asociados (TEMPORAL: para idSponsor = 9)
    /// </summary>
    private async Task<bool> VerificarSiVentaTieneInmueblesAsync(
        Guid idVentas,
        CancellationToken cancellationToken)
    {
        try
        {
            var inmuebles = await _repositorios.InmuebleRepositorio.ObtenerTodosPorIdVentasAsync(
                idVentas, cancellationToken);
            
            var tieneInmuebles = inmuebles != null && inmuebles.Count > 0;
            
            return tieneInmuebles;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al verificar si la venta tiene inmuebles (TEMPORAL para idSponsor=9)",
                ex,
                new Dictionary<string, string>
                {
                    { ClavesLogging.IdVentas, idVentas.ToString() }
                });
            
            // En caso de error, asumir que NO tiene inmuebles (es persona) para evitar errores
            return false;
        }
    }

    /// <summary>
    /// Obtiene los IDs de Affinity directamente desde los GUIDs del inmueble usando CodigoAffinity
    /// Los GUIDs de IdCatProvincia e IdCatCiudad se usan para buscar en CatalogoDetalles y obtener CodigoAffinity
    /// </summary>
    private async Task<(int provinciaIdAffinity, int ciudadIdAffinity)> ObtenerIdsAffinityDesdeInmuebleAsync(
        Inmueble inmueble,
        CancellationToken cancellationToken)
    {
        // Validar que el inmueble tenga provincia
        if (string.IsNullOrWhiteSpace(inmueble.IdCatProvincia))
        {
            throw new InvalidOperationException(
                "No se puede registrar propiedad: la provincia es requerida y DEBE venir del INMUEBLE. " +
                "IdCatProvincia del inmueble es null o vacío.");
        }

        // Validar que el inmueble tenga ciudad
        if (string.IsNullOrWhiteSpace(inmueble.IdCatCiudad))
        {
            throw new InvalidOperationException(
                "No se puede registrar propiedad: la ciudad es requerida y DEBE venir del INMUEBLE. " +
                "IdCatCiudad del inmueble es null o vacío.");
        }

        // Obtener CodigoAffinity de provincia desde CatalogoDetalles usando el GUID
        int provinciaIdAffinity;
        if (Guid.TryParse(inmueble.IdCatProvincia, out var guidProvincia))
        {
            var codigoAffinityProvincia = await ObtenerCodigoAffinityDesdeGuidAsync(
                guidProvincia, CodigoCatalogoProvincias, cancellationToken);
            
            if (string.IsNullOrWhiteSpace(codigoAffinityProvincia))
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener CodigoAffinity para la provincia del inmueble. " +
                    $"IdCatProvincia: {inmueble.IdCatProvincia}. " +
                    $"Verifique que el catálogo 'PROVINCIAS' tenga un registro con este GUID y que tenga CodigoAffinity configurado.");
            }

            // CodigoAffinity es directamente el ID de Affinity (ej: "2")
            if (!int.TryParse(codigoAffinityProvincia, out provinciaIdAffinity))
            {
                throw new InvalidOperationException(
                    $"El CodigoAffinity de la provincia no es un número válido: '{codigoAffinityProvincia}'. " +
                    $"IdCatProvincia: {inmueble.IdCatProvincia}.");
            }
        }
        else
        {
            throw new InvalidOperationException(
                $"El IdCatProvincia del inmueble no es un GUID válido: '{inmueble.IdCatProvincia}'. " +
                "Se espera un GUID para buscar en CatalogoDetalles.");
        }

        // Obtener CodigoAffinity de ciudad desde CatalogoDetalles usando el GUID
        int ciudadIdAffinity;
        if (Guid.TryParse(inmueble.IdCatCiudad, out var guidCiudad))
        {
            var codigoAffinityCiudad = await ObtenerCodigoAffinityDesdeGuidAsync(
                guidCiudad, CodigoCatalogoCiudades, cancellationToken);
            
            if (string.IsNullOrWhiteSpace(codigoAffinityCiudad))
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener CodigoAffinity para la ciudad del inmueble. " +
                    $"IdCatCiudad: {inmueble.IdCatCiudad}. " +
                    $"Verifique que el catálogo 'CIUDADES' tenga un registro con este GUID y que tenga CodigoAffinity configurado.");
            }

            // CodigoAffinity es directamente el ID de Affinity (ej: "16")
            if (!int.TryParse(codigoAffinityCiudad, out ciudadIdAffinity))
            {
                throw new InvalidOperationException(
                    $"El CodigoAffinity de la ciudad no es un número válido: '{codigoAffinityCiudad}'. " +
                    $"IdCatCiudad: {inmueble.IdCatCiudad}.");
            }
        }
        else
        {
            throw new InvalidOperationException(
                $"El IdCatCiudad del inmueble no es un GUID válido: '{inmueble.IdCatCiudad}'. " +
                "Se espera un GUID para buscar en CatalogoDetalles.");
        }

        return (provinciaIdAffinity, ciudadIdAffinity);
    }

    /// <summary>
    /// Normaliza los códigos de provincia y ciudad
    /// </summary>
    private async Task<(string codigoProvincia, string codigoCiudad)> NormalizarCodigosUbicacionAsync(
        Inmueble inmueble,
        Interviniente intervinienteTitular,
        CancellationToken cancellationToken)
    {
        var codigoProvincia = await ConvertirCodigoProvinciaDesdeOriginalAsync(
            inmueble.IdCatProvincia, cancellationToken);
        
        // Para bienes: la ciudad DEBE venir del INMUEBLE, no del interviniente
        var codigoCiudadOriginal = inmueble.IdCatCiudad;
        
        if (string.IsNullOrWhiteSpace(codigoCiudadOriginal))
        {
            throw new InvalidOperationException(
                $"No se puede registrar propiedad: la ciudad es requerida y DEBE venir del INMUEBLE. " +
                $"IdCatCiudad del inmueble: 'null' o vacío. " +
                $"IdCatCiudad del interviniente: '{intervinienteTitular.IdCatCiudad ?? "null"}' (no se usa como fallback para bienes).");
        }
        
        var codigoCiudad = await ConvertirCodigoCiudadDesdeOriginalAsync(
            codigoCiudadOriginal, cancellationToken);
        
        // Validación y fallback para Pichincha
        if (codigoProvincia == CodigosProvincia.Pic && 
            (string.IsNullOrWhiteSpace(codigoCiudad) || 
             codigoCiudad.Equals(ValoresConstantes.NoAplica, StringComparison.OrdinalIgnoreCase)))
        {
            codigoCiudad = "QUITO";
        }
        
        if (string.IsNullOrWhiteSpace(codigoCiudad))
        {
            throw new InvalidOperationException(
                $"No se puede registrar propiedad: la ciudad es requerida y DEBE venir del INMUEBLE. " +
                $"IdCatCiudad del inmueble: '{codigoCiudadOriginal ?? "null"}' (no se pudo obtener un código válido).");
        }

        return (codigoProvincia, codigoCiudad);
    }

    /// <summary>
    /// Obtiene el ID de Affinity de provincia directamente desde GUID usando CodigoAffinity
    /// </summary>
    private async Task<int?> ObtenerIdAffinityProvinciaDesdeGuidAsync(
        Guid guidProvincia,
        CancellationToken cancellationToken)
    {
        var codigoAffinity = await ObtenerCodigoAffinityDesdeGuidAsync(
            guidProvincia, CodigoCatalogoProvincias, cancellationToken);
        
        if (string.IsNullOrWhiteSpace(codigoAffinity))
        {
            return null;
        }

        // CodigoAffinity es directamente el ID de Affinity (ej: "2")
        if (int.TryParse(codigoAffinity, out var idAffinity))
        {
            return idAffinity;
        }

        return null;
    }

    /// <summary>
    /// Obtiene el ID de Affinity de ciudad directamente desde GUID usando CodigoAffinity
    /// </summary>
    private async Task<int?> ObtenerIdAffinityCiudadDesdeGuidAsync(
        Guid guidCiudad,
        CancellationToken cancellationToken)
    {
        var codigoAffinity = await ObtenerCodigoAffinityDesdeGuidAsync(
            guidCiudad, CodigoCatalogoCiudades, cancellationToken);
        
        if (string.IsNullOrWhiteSpace(codigoAffinity))
        {
            return null;
        }

        // CodigoAffinity es directamente el ID de Affinity (ej: "16")
        if (int.TryParse(codigoAffinity, out var idAffinity))
        {
            return idAffinity;
        }

        return null;
    }

    /// <summary>
    /// Obtiene el ID de Affinity de género directamente desde GUID usando CodigoAffinity
    /// Valida que el registro en CatalogoDetalles tenga Activo=1 (ya validado en ObtenerCodigoAffinityDesdeGuidAsync)
    /// </summary>
    private async Task<int?> ObtenerIdAffinityGeneroDesdeGuidAsync(
        Guid guidGenero,
        CancellationToken cancellationToken)
    {
        var codigoAffinity = await ObtenerCodigoAffinityDesdeGuidAsync(
            guidGenero, CodigoCatalogoGeneros, cancellationToken);
        
        if (string.IsNullOrWhiteSpace(codigoAffinity))
        {
            return null;
        }

        // CodigoAffinity es directamente el ID de Affinity (ej: "1" para masculino, "2" para femenino)
        if (int.TryParse(codigoAffinity, out var idAffinity))
        {
            return idAffinity;
        }

        return null;
    }

    /// <summary>
    /// Convierte códigos de ubicación a IDs de Affinity
    /// Si viene como GUID, obtiene directamente CodigoAffinity desde CatalogoDetalles
    /// Si viene como código, busca en el catálogo de Affinity
    /// </summary>
    private async Task<(int provinciaIdAffinity, int ciudadIdAffinity)> ConvertirCodigosUbicacionAIdsAsync(
        string codigoProvincia,
        string codigoCiudad,
        CancellationToken cancellationToken)
    {
        int provinciaIdAffinity;
        
        // Si es un GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
        if (Guid.TryParse(codigoProvincia, out var guidProvincia))
        {
            var provinciaIdNullable = await ObtenerIdAffinityProvinciaDesdeGuidAsync(guidProvincia, cancellationToken);
            if (!provinciaIdNullable.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener CodigoAffinity para la provincia. " +
                    $"GUID: {guidProvincia}. " +
                    $"Verifique que el catálogo 'PROVINCIAS' tenga un registro con este GUID y que tenga CodigoAffinity configurado.");
            }
            provinciaIdAffinity = provinciaIdNullable.Value;
        }
        else
        {
            // Si es código, buscar en el catálogo de Affinity
            var provinciaIdAffinityNullable = await ConvertirCodigoProvinciaAIdAffinityAsync(
                codigoProvincia, cancellationToken);
            
            if (!provinciaIdAffinityNullable.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo convertir el código de provincia '{codigoProvincia}' a ID de Affinity. " +
                    $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo. " +
                    $"Verifique que el servicio 'saludsa-catalogos-api' esté ejecutándose y accesible.");
            }

            provinciaIdAffinity = provinciaIdAffinityNullable.Value;
        }

        int ciudadIdAffinity;
        
        // Si es un GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
        if (Guid.TryParse(codigoCiudad, out var guidCiudad))
        {
            var ciudadIdNullable = await ObtenerIdAffinityCiudadDesdeGuidAsync(guidCiudad, cancellationToken);
            if (!ciudadIdNullable.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo obtener CodigoAffinity para la ciudad. " +
                    $"GUID: {guidCiudad}. " +
                    $"Verifique que el catálogo 'CIUDADES' tenga un registro con este GUID y que tenga CodigoAffinity configurado.");
            }
            ciudadIdAffinity = ciudadIdNullable.Value;
        }
        else
        {
            // Si es código, buscar en el catálogo de Affinity
            var ciudadIdAffinityNullable = await ConvertirCodigoCiudadAIdAffinityAsync(
                codigoCiudad, provinciaIdAffinity, cancellationToken);
            
            if (!ciudadIdAffinityNullable.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo convertir el código de ciudad '{codigoCiudad}' a ID de Affinity. " +
                    $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.");
            }

            ciudadIdAffinity = ciudadIdAffinityNullable.Value;
        }

        return (provinciaIdAffinity, ciudadIdAffinity);
    }

    /// <summary>
    /// Obtiene el ID de vendedor de Affinity con fallback
    /// </summary>
    private static async Task<int> ObtenerVendedorIdAffinityConFallbackAsync()
    {
        var vendedorIdAffinityNullable = await ObtenerIdAffinityVendedorAsync();
        
            if (!vendedorIdAffinityNullable.HasValue)
            {
                return ValoresAdicionales.VendedorIdAffinityFallback;
            }

        return vendedorIdAffinityNullable.Value;
    }

    /// <summary>
    /// Obtiene datos de teléfono para bienes
    /// </summary>
    private static (string telefono, int tipoTelefonoId) ObtenerDatosTelefonoParaBienes(Interviniente intervinienteTitular)
    {
        var (telefono, _, tipoTelefonoId) = ObtenerDatosTelefono(intervinienteTitular);
        return (telefono, tipoTelefonoId);
    }

    /// <summary>
    /// Obtiene email con fallback
    /// </summary>
    private async Task<string> ObtenerEmailConFallbackAsync(
        Interviniente intervinienteTitular,
        Interviniente? intervinienteFacturacion,
        Guid idClienteTipoTitular,
        CancellationToken cancellationToken)
    {
        var email = intervinienteTitular.CorreoElectronico ?? intervinienteFacturacion?.CorreoElectronico;
        
        if (string.IsNullOrWhiteSpace(email))
        {
            email = await ObtenerEmailDesdeContactosAsync(idClienteTipoTitular, cancellationToken);
        }

        if (string.IsNullOrWhiteSpace(email))
        {
            email = ValoresAdicionales.EmailFallback;
        }

        return email;
    }


    /// <summary>
    /// Prepara datos de método de pago para bienes
    /// </summary>
    private async Task<(string? tipoCuenta, string numeroCuenta, int tipoCuentaIdAffinity)> PrepararDatosMetodoPagoParaBienesAsync(
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken)
    {
        var (_, tipoCuenta, numeroCuenta, _) = ExtraerDatosMetodoPago(metodoPagoActivo);
        
        if (string.IsNullOrWhiteSpace(numeroCuenta))
        {
            numeroCuenta = ValoresAdicionales.NumeroCuentaFallback;
        }

        var tipoCuentaIdAffinityNullable = await ConvertirCodigoTipoCuentaAIdAffinityAsync(tipoCuenta, cancellationToken);
        int tipoCuentaIdAffinity;
        
        if (!tipoCuentaIdAffinityNullable.HasValue)
        {
            tipoCuentaIdAffinity = ValoresAdicionales.TipoCuentaIdAffinityFallbackValor;
        }
        else
        {
            tipoCuentaIdAffinity = tipoCuentaIdAffinityNullable.Value;
        }

        return (tipoCuenta, numeroCuenta, tipoCuentaIdAffinity);
    }

    /// <summary>
    /// Obtiene código de identificación con fallback
    /// </summary>
    private async Task<string> ObtenerCodigoIdentificacionConFallbackAsync(
        string? tipoIdentificacion,
        CancellationToken cancellationToken)
    {
        var codigoIdentificacion = ValoresAdicionales.Cedula;
        
        if (!string.IsNullOrWhiteSpace(tipoIdentificacion))
        {
            var codigoIdentificacionObtenido = await ObtenerCodigoIdentificacionDesdeCatalogoAsync(
                tipoIdentificacion, cancellationToken);
            
            if (!string.IsNullOrWhiteSpace(codigoIdentificacionObtenido))
            {
                codigoIdentificacion = codigoIdentificacionObtenido;
            }
        }

        return codigoIdentificacion;
    }

    /// <summary>
    /// Determina las coberturas y datos de bienes
    /// </summary>
    private static (bool tieneCoberturaEstructura, int? estructuraId, string? nombreNegocio) DeterminarCoberturasYBienes(
        Inmueble inmueble,
        Interviniente intervinienteTitular)
    {
        var tieneCoberturaEstructura = !string.IsNullOrWhiteSpace(inmueble.DetalleEstructura) || 
                                      inmueble.IdCatTipoBien?.Contains("ESTRUCTURA", StringComparison.OrdinalIgnoreCase) == true ||
                                      inmueble.IdCatTipoBien?.Contains("EDIFICACION", StringComparison.OrdinalIgnoreCase) == true;
        
        var estructuraId = tieneCoberturaEstructura ? (int?)1 : null;
        var nombreNegocio = !string.IsNullOrWhiteSpace(intervinienteTitular.RazonSocial) 
            ? intervinienteTitular.RazonSocial 
            : null;

        return (tieneCoberturaEstructura, estructuraId, nombreNegocio);
    }



    /// <summary>
    /// Prepara los datos de facturación convirtiendo códigos a IDs de Affinity
    /// Si IdCatProvincia/IdCatCiudad son GUIDs, obtiene directamente CodigoAffinity desde CatalogoDetalles
    /// </summary>
    private async Task<DatosFacturacionAffinity?> PrepararDatosFacturacionAsync(
        Interviniente intervinienteFacturacion,
        CancellationToken cancellationToken)
    {
        // Convertir código de tipo de identificación
        var codigoIdentificacion = await ObtenerCodigoIdentificacionConFallbackAsync(
            intervinienteFacturacion.IdCatTipoIdentificacion, cancellationToken);

        // Convertir códigos de ubicación a IDs de Affinity
        // Si es GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
        int? provinciaIdFacturacionNullable = null;
        
        if (!string.IsNullOrWhiteSpace(intervinienteFacturacion.IdCatProvincia))
        {
            if (Guid.TryParse(intervinienteFacturacion.IdCatProvincia, out var guidProvinciaFacturacion))
            {
                // Es un GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
                provinciaIdFacturacionNullable = await ObtenerIdAffinityProvinciaDesdeGuidAsync(
                    guidProvinciaFacturacion, cancellationToken);
            }
            else
            {
                // No es GUID, convertir como código normalmente
                var codigoProvinciaFacturacion = await ConvertirCodigoProvinciaDesdeOriginalAsync(
                    intervinienteFacturacion.IdCatProvincia, cancellationToken);
                provinciaIdFacturacionNullable = await ConvertirCodigoProvinciaAIdAffinityAsync(
                    codigoProvinciaFacturacion, cancellationToken);
            }
        }
        
        if (!provinciaIdFacturacionNullable.HasValue)
        {
            _loggerEventGrid.Warning(
                "No se pudo convertir código de provincia de facturación a ID de Affinity",
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoProvincia, intervinienteFacturacion.IdCatProvincia ?? "null" },
                    { ClavesLogging.IdInterviniente, intervinienteFacturacion.IdIntervinientes.ToString() }
                });
            return null; // Si no se puede convertir, no incluir facturación
        }

        int? ciudadIdFacturacionNullable = null;
        
        if (!string.IsNullOrWhiteSpace(intervinienteFacturacion.IdCatCiudad))
        {
            if (Guid.TryParse(intervinienteFacturacion.IdCatCiudad, out var guidCiudadFacturacion))
            {
                // Es un GUID, obtener directamente CodigoAffinity desde CatalogoDetalles
                ciudadIdFacturacionNullable = await ObtenerIdAffinityCiudadDesdeGuidAsync(
                    guidCiudadFacturacion, cancellationToken);
            }
            else
            {
                // No es GUID, convertir como código normalmente
                var codigoCiudadFacturacion = await ConvertirCodigoCiudadDesdeOriginalAsync(
                    intervinienteFacturacion.IdCatCiudad, cancellationToken);
                ciudadIdFacturacionNullable = await ConvertirCodigoCiudadAIdAffinityAsync(
                    codigoCiudadFacturacion, provinciaIdFacturacionNullable.Value, cancellationToken);
            }
        }

        if (!ciudadIdFacturacionNullable.HasValue)
        {
            _loggerEventGrid.Warning(
                "No se pudo convertir código de ciudad de facturación a ID de Affinity",
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoCiudad, intervinienteFacturacion.IdCatCiudad ?? "null" },
                    { ClavesLogging.IdInterviniente, intervinienteFacturacion.IdIntervinientes.ToString() }
                });
            return null; // Si no se puede convertir, no incluir facturación
        }

        // Obtener datos de teléfono para facturación (puede no tener teléfono)
        string telefonoFacturacion = string.Empty;
        int tipoTelefonoIdFacturacion = 0;
        try
        {
            var datosTelefono = ObtenerDatosTelefono(intervinienteFacturacion);
            telefonoFacturacion = datosTelefono.Telefono;
            tipoTelefonoIdFacturacion = datosTelefono.TipoTelefonoId;
        }
        catch (InvalidOperationException)
        {
            // Si no tiene teléfono, continuar sin él
            telefonoFacturacion = string.Empty;
            tipoTelefonoIdFacturacion = 0;
        }
        
        // Convertir provincia del teléfono si existe
        int? provinciaTelefonoIdAffinity = null;
        if (!string.IsNullOrWhiteSpace(telefonoFacturacion) && tipoTelefonoIdFacturacion > 0)
        {
            // La provincia del teléfono generalmente es la misma que la provincia de facturación
            provinciaTelefonoIdAffinity = provinciaIdFacturacionNullable.Value;
        }

        // Determinar nombre y apellido (puede ser persona o empresa)
        var nombre = !string.IsNullOrWhiteSpace(intervinienteFacturacion.RazonSocial)
            ? intervinienteFacturacion.RazonSocial
            : intervinienteFacturacion.Nombres ?? string.Empty;
        
        // Affinity requiere que LastName siempre tenga un valor, incluso para empresas
        var apellido = !string.IsNullOrWhiteSpace(intervinienteFacturacion.RazonSocial)
            ? "-" // Si es empresa, usar "-" como valor por defecto para cumplir con el requerimiento de Affinity
            : (!string.IsNullOrWhiteSpace(intervinienteFacturacion.Apellidos) 
                ? intervinienteFacturacion.Apellidos 
                : "-"); // Si no hay apellido, usar "-" como valor por defecto

        return new DatosFacturacionAffinity(
            codigoIdentificacion,
            intervinienteFacturacion.NumeroIdentificacion ?? string.Empty,
            nombre,
            apellido,
            ciudadIdFacturacionNullable.Value,
            intervinienteFacturacion.Direccion ?? string.Empty,
            intervinienteFacturacion.CorreoElectronico ?? string.Empty,
            provinciaTelefonoIdAffinity,
            telefonoFacturacion);
    }

    /// <summary>
    /// Construye el request para registrar propiedad
    /// Todos los datos de dirección, calles y demás campos del inmueble se toman de la tabla Inmuebles
    /// </summary>
    private static object ConstruirRequestRegistrarPropiedad(DatosRequestRegistrarPropiedad datos)
    {
        // Construir sucursal con TODOS los datos del INMUEBLE (no del interviniente)
        var sucursal = new
        {
            ciudadId = datos.CiudadIdAffinity,
            direccion = datos.Direccion, // Dirección completa construida desde inmueble
            porcentajeContenido = datos.TieneCoberturaContenido ? (decimal?)100 : null,
            porcentajeEstructura = datos.TieneCoberturaEstructura ? (decimal?)100 : null,
            // Todos los campos de dirección del INMUEBLE
            callePrincipal = !string.IsNullOrWhiteSpace(datos.Inmueble.CallePrincipal) ? datos.Inmueble.CallePrincipal : null,
            calleSecundaria = !string.IsNullOrWhiteSpace(datos.Inmueble.CalleSecundaria) ? datos.Inmueble.CalleSecundaria : null,
            sector = !string.IsNullOrWhiteSpace(datos.Inmueble.Sector) ? datos.Inmueble.Sector : null,
            numeracion = !string.IsNullOrWhiteSpace(datos.Inmueble.NumeroCasa) ? datos.Inmueble.NumeroCasa : null,
            informacionAdicional = ConstruirInformacionAdicionalInmueble(datos.Inmueble),
            // Materiales de estructura hardcodeados por ahora
            materialesEstructura = MaterialesEstructuraAffinity.MaterialesPorDefecto
        };

        // Construir request en formato RegistrarPropiedadRequest (que espera la API de catálogos)
        // La API de catálogos luego lo mapea a AffinityPropiedadRequest con el formato correcto
        return new
        {
            codigoIdentificacion = datos.CodigoIdentificacion,
            identificacion = datos.DatosTitular.NumeroIdentificacion ?? string.Empty,
            nombre = datos.DatosTitular.Nombres ?? string.Empty,
            apellido = datos.DatosTitular.Apellidos ?? string.Empty,
            fechaNacimiento = datos.DatosTitular.FechaNacimiento?.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            vendedorId = datos.VendedorIdAffinity,
            detallePlanId = datos.Venta.IdPlan,
            provinciaId = datos.ProvinciaIdAffinity,
            ciudadId = datos.CiudadIdAffinity,
            tipoCuentaId = datos.TipoCuentaIdAffinity,
            numeroCuenta = datos.NumeroCuenta ?? ValoresAdicionales.NumeroCuentaFallback,
            tieneCoberturaContenido = datos.TieneCoberturaContenido,
            tieneCoberturaEstructura = datos.TieneCoberturaEstructura,
            estructuraId = datos.EstructuraIdValor,
            nombreNegocio = datos.NombreNegocioValor ?? string.Empty, // Asegurar que business_name siempre esté presente
            direccion = datos.Direccion, // Dirección completa construida desde inmueble
            email = datos.Email,
            cuentaOnlineId = (int?)1, // account_online_id: Siempre usar 1 por ahora
            anoConstruccion = datos.Inmueble.AnioConstruccion?.ToString(),
            numeroPisos = datos.Inmueble.NumeroPisos,
            // Telefono y TipoTelefonoId como campos separados (formato que espera RegistrarPropiedadRequest)
            telefono = datos.Telefono,
            tipoTelefonoId = datos.TipoTelefonoId,
            // Campos de dirección del INMUEBLE en el request principal
            callesPrincipales = !string.IsNullOrWhiteSpace(datos.Inmueble.CallePrincipal) ? datos.Inmueble.CallePrincipal : null,
            numeracion = !string.IsNullOrWhiteSpace(datos.Inmueble.NumeroCasa) ? datos.Inmueble.NumeroCasa : null,
            facturacion = datos.DatosFacturacion != null ? new
            {
                codigoIdentificacion = datos.DatosFacturacion.CodigoIdentificacion,
                identificacion = datos.DatosFacturacion.Identificacion,
                nombre = datos.DatosFacturacion.Nombre,
                apellido = datos.DatosFacturacion.Apellido,
                ciudadId = datos.DatosFacturacion.CiudadIdAffinity,
                direccion = datos.DatosFacturacion.Direccion,
                email = datos.DatosFacturacion.Email,
                provinciaTelefonoId = datos.DatosFacturacion.ProvinciaTelefonoIdAffinity,
                telefono = datos.DatosFacturacion.Telefono
            } : (object?)null,
            // Sucursal con TODOS los datos del INMUEBLE
            sucursales = new[] { sucursal }
        };
    }

    /// <summary>
    /// Construye la información adicional del inmueble combinando campos adicionales
    /// </summary>
    private static string? ConstruirInformacionAdicionalInmueble(Inmueble inmueble)
    {
        var partes = new List<string>();

        if (!string.IsNullOrWhiteSpace(inmueble.NombreConjunto))
        {
            partes.Add($"Conjunto: {inmueble.NombreConjunto.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(inmueble.NumeroManzana))
        {
            partes.Add($"Manzana: {inmueble.NumeroManzana.Trim()}");
        }

        if (inmueble.DistanciaMarMetros.HasValue)
        {
            partes.Add($"Distancia al mar: {inmueble.DistanciaMarMetros.Value} metros");
        }

        if (inmueble.EsRegionInsular == true)
        {
            partes.Add("Región Insular");
        }

        if (inmueble.EsZonaUrbana.HasValue)
        {
            partes.Add(inmueble.EsZonaUrbana.Value ? "Zona Urbana" : "Zona Rural");
        }

        if (!string.IsNullOrWhiteSpace(inmueble.Observaciones))
        {
            partes.Add($"Observaciones: {inmueble.Observaciones.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(inmueble.DetalleEstructura))
        {
            partes.Add($"Detalle Estructura: {inmueble.DetalleEstructura.Trim()}");
        }

        return partes.Count > 0 ? string.Join("; ", partes) : null;
    }

    /// <summary>
    /// Envía el request para registrar propiedad y procesa la respuesta
    /// </summary>
    private async Task<(string? numeroCertificado, long? contratoId)> EnviarRegistroPropiedadAsync(
        object registrarPropiedadRequest,
        string catalogosBaseUrl,
        CancellationToken cancellationToken)
    {
        var jsonBody = JsonSerializer.Serialize(registrarPropiedadRequest);
        var httpClient = _httpClientFactory.CreateClient();
        httpClient.BaseAddress = new Uri(catalogosBaseUrl);
        // Timeout aumentado a 120 segundos porque el registro de propiedad en Affinity puede tomar más tiempo
        httpClient.Timeout = TimeSpan.FromSeconds(120);

        var content = new StringContent(jsonBody, Encoding.UTF8, ValoresConstantes.ApplicationJson);
        var response = await httpClient.PostAsync("/api/catalogos/v1/registrar-propiedad", content, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            
            // Intentar extraer el error de Affinity del JSON de RespuestaError
            try
            {
                var errorJson = JsonSerializer.Deserialize<JsonElement>(errorContent);
                
                // Buscar el mensaje en diferentes propiedades posibles
                string? mensajeError = null;
                
                // 1. Si el errorContent ya es un JSON de error de Affinity (contiene "errors" y "status"), devolverlo directamente
                if (errorContent.TrimStart().StartsWith("{") && 
                    (errorContent.Contains("\"errors\"") || errorContent.Contains("\"error\"")) && 
                    errorContent.Contains("\"status\""))
                {
                    throw new InvalidOperationException(errorContent);
                }
                
                // 2. Buscar en error.message
                if (errorJson.TryGetProperty("error", out var errorElement) && 
                    errorElement.TryGetProperty("message", out var messageElement))
                {
                    mensajeError = messageElement.GetString();
                }
                // 3. Buscar en mensaje (nivel raíz) - RespuestaError de catalogos API
                else if (errorJson.TryGetProperty("mensaje", out var mensajeElement))
                {
                    mensajeError = mensajeElement.GetString();
                }
                // 4. Buscar en message (nivel raíz)
                else if (errorJson.TryGetProperty("message", out var messageElement2))
                {
                    mensajeError = messageElement2.GetString();
                }
                
                // Si encontramos un mensaje y es un JSON de error de Affinity, devolverlo directamente
                if (!string.IsNullOrWhiteSpace(mensajeError))
                {
                    // Si el mensaje es un JSON de error de Affinity (contiene "errors" y "status"), devolverlo directamente
                    if (mensajeError.TrimStart().StartsWith("{") && 
                        (mensajeError.Contains("\"errors\"") || mensajeError.Contains("\"error\"")) && 
                        mensajeError.Contains("\"status\""))
                    {
                        throw new InvalidOperationException(mensajeError);
                    }
                    
                    // Si el mensaje contiene el JSON de error de Affinity escapado, intentar deserializarlo
                    if (mensajeError.Contains("\\\"errors\\\"") || mensajeError.Contains("\\\"error\\\""))
                    {
                        try
                        {
                            var mensajeDeserializado = JsonSerializer.Deserialize<string>(mensajeError);
                            if (!string.IsNullOrWhiteSpace(mensajeDeserializado) && 
                                mensajeDeserializado.TrimStart().StartsWith("{") && 
                                (mensajeDeserializado.Contains("\"errors\"") || mensajeDeserializado.Contains("\"error\"")) && 
                                mensajeDeserializado.Contains("\"status\""))
                            {
                                throw new InvalidOperationException(mensajeDeserializado);
                            }
                        }
                        catch (JsonException)
                        {
                            // Continuar con el mensaje original
                        }
                    }
                }
                // Si el mensaje está vacío pero el errorContent tiene estructura de error de Affinity, usar el contenido completo
                else if (errorContent.TrimStart().StartsWith("{") && 
                         (errorContent.Contains("\"errors\"") || errorContent.Contains("\"error\"")) && 
                         errorContent.Contains("\"status\""))
                {
                    throw new InvalidOperationException(errorContent);
                }
            }
            catch (JsonException)
            {
                // Si no se puede parsear como JSON, verificar si es directamente el error de Affinity
                if (errorContent.TrimStart().StartsWith("{") && 
                    (errorContent.Contains("\"errors\"") || errorContent.Contains("\"error\"")) && 
                    errorContent.Contains("\"status\""))
                {
                    throw new InvalidOperationException(errorContent);
                }
            }
            
            // Si no se pudo extraer el error de Affinity, devolver el error completo
            throw new InvalidOperationException(errorContent);
        }

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
        var respuesta = JsonSerializer.Deserialize<JsonElement>(responseContent);

        string? numeroCertificado = null;
        long? contratoId = null;

        if (respuesta.TryGetProperty(ClavesJson.Datos, out var datosElement))
        {
            if (datosElement.TryGetProperty(ClavesJson.NumeroCertificado, out var certElement) ||
                datosElement.TryGetProperty(ClavesJson.NumeroCertificadoSnakeCase, out certElement))
            {
                numeroCertificado = certElement.GetString();
            }
            
            if (datosElement.TryGetProperty(ClavesJson.ContratoId, out var contratoIdElement) ||
                datosElement.TryGetProperty(ClavesJson.ContratoIdSnakeCase, out contratoIdElement) ||
                datosElement.TryGetProperty(ClavesJson.ContratoIdPascalCase, out contratoIdElement))
            {
                contratoId = contratoIdElement.GetInt64();
            }
        }

        return (numeroCertificado, contratoId);
    }

    /// <summary>
    /// Construye la dirección completa desde los campos del inmueble
    /// Si no hay campos, retorna una dirección por defecto para evitar errores
    /// </summary>
    private static string ConstruirDireccionDesdeInmueble(Inmueble inmueble)
    {
        var partesDireccion = new List<string>();

        // Calle Principal
        if (!string.IsNullOrWhiteSpace(inmueble.CallePrincipal))
        {
            partesDireccion.Add(inmueble.CallePrincipal.Trim());
        }

        // Calle Secundaria (si existe)
        if (!string.IsNullOrWhiteSpace(inmueble.CalleSecundaria))
        {
            partesDireccion.Add(inmueble.CalleSecundaria.Trim());
        }

        // Sector
        if (!string.IsNullOrWhiteSpace(inmueble.Sector))
        {
            partesDireccion.Add(inmueble.Sector.Trim());
        }

        // Nombre Conjunto (si existe)
        if (!string.IsNullOrWhiteSpace(inmueble.NombreConjunto))
        {
            partesDireccion.Add(inmueble.NombreConjunto.Trim());
        }

        // Número Manzana (si existe)
        if (!string.IsNullOrWhiteSpace(inmueble.NumeroManzana))
        {
            partesDireccion.Add($"Mzna. {inmueble.NumeroManzana.Trim()}");
        }

        // Número Casa
        if (!string.IsNullOrWhiteSpace(inmueble.NumeroCasa))
        {
            partesDireccion.Add($"Casa {inmueble.NumeroCasa.Trim()}");
        }

        // Si no hay ninguna parte, usar dirección por defecto
        if (partesDireccion.Count == 0)
        {
            return "Dirección no especificada"; // Hardcodeado: dirección por defecto cuando no hay datos
        }

        return string.Join(", ", partesDireccion);
    }

}
