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
    private const string IdGrupoProducto = "IdGrupoProducto";
    private const string CodigoProvincia = "CodigoProvincia";
    private const string IdAffinity = "IdAffinity";
    private const string StatusDetail = "StatusDetail";
    private const string CodigoCiudad = "CodigoCiudad";
    private const string ProvinciaIdAffinity = "ProvinciaIdAffinity";
    private const string NoAplica = "NO_APLICA";
    private const string IdIntervinienteTitular = "IdIntervinienteTitular";
    private const string CodigoProvinciaNormalizado = "CodigoProvinciaNormalizado";
    private const string CodigoCiudadNormalizado = "CodigoCiudadNormalizado";
    private const string CodigoProvinciaOriginal = "CodigoProvinciaOriginal";
    private const string IdCompania = "IdCompania";
    private const string IdEmpresa = "IdEmpresa";
    private const string EsPersona = "EsPersona";
    private const string NombrePlan = "NombrePlan";
    private const string IdCatFormaPago = "IdCatFormaPago";
    private const string IdMetodosPago = "IdMetodosPago";
    private const string IdClientes = "IdClientes";
    private const string IdClienteTipoContratante = "IdClienteTipoContratante";
    private const string IdClienteTipoTitular = "IdClienteTipoTitular";
    private const string IdClientesMetodoPago = "IdClientesMetodoPago";
    private const string ErrorContent = "ErrorContent";
    private const string ResponseContent = "ResponseContent";
    private const string IdCatProvinciaOriginal = "IdCatProvinciaOriginal";
    private const string IdCatCiudadOriginal = "IdCatCiudadOriginal";
    private const string CodigoTipoIdentificacion = "CodigoTipoIdentificacion";
    private const string IdVendedor = "IdVendedor";
    private const string VendedorIdAffinityFallback = "VendedorIdAffinityFallback";
    private const string IdCatGeneroOriginal = "IdCatGeneroOriginal";
    private const string CallePrincipal = "CallePrincipal";
    private const string Sector = "Sector";
    private const string NumeroCasa = "NumeroCasa";
    private const string EstructuraId = "EstructuraId";
    private const string NombreNegocio = "NombreNegocio";
    private const string ApplicationJson = "application/json";
    private const string CatalogosApiBaseUrl = "CatalogosApi:BaseUrl";
    
    /// <summary>
    /// Constantes para claves JSON repetidas (S1192)
    /// </summary>
    private static class ClavesJson
    {
        public const string PlanId = "planId";
        public const string Id = "id";
        public const string PlanIdAlt = "plan_id";
        public const string NombrePlan = "nombrePlan";
        public const string Nombre = "nombre";
        public const string Metadata = "metadata";
        public const string TipoProducto = "tipoProducto";
        public const string TipoCliente = "tipoCliente";
        public const string PlanProductTypeName = "plan_product_type_name";
        public const string Data = "data";
        public const string Datos = "datos";
        public const string Productos = "productos";
        public const string Planes = "planes";
        public const string Contenido = "contenido";
        public const string Estructura = "estructura";
        public const string Mensual = "mensual";
        public const string Anual = "anual";
        public const string Code = "code";
        public const string Name = "name";
        public const string IdTipoPago = "idTipoPago";
        public const string NumeroTarjeta = "NumeroTarjeta";
        public const string TipoTarjeta = "TipoTarjeta";
        public const string NumeroCuenta = "NumeroCuenta";
        public const string TipoCuenta = "TipoCuenta";
        public const string TransferenciaBancaria = "TransferenciaBancaria";
    }
    
    /// <summary>
    /// Constantes para valores de tipo de plan/producto repetidos (S1192)
    /// </summary>
    private static class ValoresTipoPlan
    {
        public const string Persona = "PERSONA";
        public const string Bienes = "BIENES";
        public const string Propiedad = "PROPIEDAD";
        public const string Propiedades = "PROPIEDADES";
        public const string Natural = "NATURAL";
        public const string Juridica = "JURIDICA";
        public const string JuridicaConAcento = "JURÍDICA";
    }
    
    /// <summary>
    /// Constantes para códigos de provincia repetidos (S1192)
    /// </summary>
    private static class CodigosProvincia
    {
        public const string Pic = "PIC";
        public const string Pich = "PICH";
        public const string Pichincha = "PICHINCHA";
    }
    
    /// <summary>
    /// Constantes para valores de género repetidos (S1192)
    /// </summary>
    private static class ValoresGenero
    {
        public const string Masculino = "MASCULINO";
        public const string Femenino = "FEMENINO";
        public const string M = "M";
        public const string F = "F";
    }
    
    /// <summary>
    /// Constantes para valores adicionales repetidos (S1192)
    /// </summary>
    private static class ValoresAdicionales
    {
        public const string Quito = "QUITO";
        public const string Cedula = "CEDULA";
        public const string Cel = "CEL";
        public const string Tel = "TEL";
        public const string Null = "null";
        public const string EmailFallback = "cliente@ejemplo.com";
        public const string NumeroCuentaFallback = "0000000000";
        public const int VendedorIdAffinityFallback = 227;
        public const int TipoCuentaIdAffinityFallback = 1;
    }
    
    /// <summary>
    /// Constantes para claves de logging repetidas (S1192)
    /// </summary>
    private static class ClavesLogging
    {
        public const string Exito = "Exito";
        public const string DatosEsNull = "DatosEsNull";
        public const string CantidadDatos = "CantidadDatos";
        public const string CodigoNormalizado = "CodigoNormalizado";
        public const string TotalProvincias = "TotalProvincias";
        public const string TotalCiudades = "TotalCiudades";
        public const string TotalGeneros = "TotalGeneros";
        public const string CodeEncontrado = "CodeEncontrado";
        public const string NameEncontrado = "NameEncontrado";
        public const string CodigoBuscado = "CodigoBuscado";
        public const string CodigoBuscadoNormalizado = "CodigoBuscadoNormalizado";
        public const string CodeNormalizado = "CodeNormalizado";
        public const string IdProvincia = "IdProvincia";
        public const string IdCiudadLong = "IdCiudadLong";
        public const string IdAffinityLong = "IdAffinityLong";
        public const string CodigoGenero = "CodigoGenero";
        public const string CodigoTipoCuenta = "CodigoTipoCuenta";
        public const string ProvinciasDisponibles = "ProvinciasDisponibles";
        public const string CiudadesDisponibles = "CiudadesDisponibles";
        public const string HttpError = "HttpError";
    }
    
    /// <summary>
    /// Constantes para mensajes de logging repetidos (S1192)
    /// </summary>
    private static class MensajesLogging
    {
        public const string ServicioCatalogosNoDisponibleGrpc = "El servicio de catálogos no está disponible (gRPC Unavailable)";
        public const string ErrorDeserializarJsonProvincias = "Error al deserializar respuesta JSON del catálogo de provincias";
        public const string ErrorDeserializarJsonCiudades = "Error al deserializar respuesta JSON del catálogo de ciudades";
        public const string ErrorDeserializarJsonTiposIdentificacion = "Error al deserializar respuesta JSON del catálogo de tipos de identificación";
        public const string ErrorConvertirCodigoProvincia = "Error al convertir código de provincia a ID de Affinity";
        public const string ErrorConvertirCodigoCiudad = "Error al convertir código de ciudad a ID de Affinity";
        public const string ErrorObtenerCodigoIdentificacion = "Error al obtener código de identificación desde catálogo de Affinity";
        public const string NoSePudoObtenerProvincias = "No se pudo obtener provincias desde el catálogo de Affinity";
        public const string NoSePudoObtenerCiudades = "No se pudo obtener ciudades desde el catálogo de Affinity";
    }
    
    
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
        public IInmuebleRepositorio InmuebleRepositorio { get; }

        public DependenciasRepositoriosVenta(
            IVentaRepositorio ventaRepositorio,
            IClienteRepositorio clienteRepositorio,
            IIntervinienteRepositorio intervinienteRepositorio,
            IDocumentoRepositorio documentoRepositorio,
            IMetodoPagoClienteRepositorio metodoPagoClienteRepositorio,
            IContactoRepositorio contactoRepositorio,
            IInmuebleRepositorio inmuebleRepositorio)
        {
            VentaRepositorio = ventaRepositorio ?? throw new ArgumentNullException(nameof(ventaRepositorio));
            ClienteRepositorio = clienteRepositorio ?? throw new ArgumentNullException(nameof(clienteRepositorio));
            IntervinienteRepositorio = intervinienteRepositorio ?? throw new ArgumentNullException(nameof(intervinienteRepositorio));
            DocumentoRepositorio = documentoRepositorio ?? throw new ArgumentNullException(nameof(documentoRepositorio));
            MetodoPagoClienteRepositorio = metodoPagoClienteRepositorio ?? throw new ArgumentNullException(nameof(metodoPagoClienteRepositorio));
            ContactoRepositorio = contactoRepositorio ?? throw new ArgumentNullException(nameof(contactoRepositorio));
            InmuebleRepositorio = inmuebleRepositorio ?? throw new ArgumentNullException(nameof(inmuebleRepositorio));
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
                    { IdCompania, venta.IdCompania.ToString() },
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
    /// Obtiene el método de pago desde la tabla MetodosPago usando IdCatFormaPago de Ventas
    /// Si IdCatFormaPago está presente, busca específicamente ese método de pago
    /// Si no está presente o no se encuentra, busca métodos de pago del cliente contratante (o titular)
    /// </summary>
    private async Task<List<MetodoPagoCliente>> ObtenerMetodosPagoAsync(
        Venta venta,
        CancellationToken cancellationToken)
    {
        // Si IdCatFormaPago está presente, buscar específicamente ese método de pago
        if (!string.IsNullOrWhiteSpace(venta.IdCatFormaPago) && 
            Guid.TryParse(venta.IdCatFormaPago, out var idMetodosPago))
        {
            var metodoPago = await _repositorios.MetodoPagoClienteRepositorio.ObtenerPorIdAsync(
                idMetodosPago, cancellationToken);
            
            if (metodoPago != null)
            {
                // Validar que el método de pago pertenezca al cliente contratante o titular
                if (metodoPago.IdClientes == venta.IdClienteTipoContratante || 
                    metodoPago.IdClientes == venta.IdClienteTipoTitular)
                {
                    _loggerEventGrid.Info(
                        "Método de pago encontrado usando IdCatFormaPago de Ventas",
                        new Dictionary<string, string>
                        {
                            { IdCatFormaPago, venta.IdCatFormaPago },
                            { IdMetodosPago, metodoPago.IdMetodosPago.ToString() },
                            { IdClientes, metodoPago.IdClientes.ToString() }
                        });
                    return new List<MetodoPagoCliente> { metodoPago };
                }
                else
                {
                    _loggerEventGrid.Warning(
                        "El método de pago encontrado no pertenece al cliente de la venta",
                        new Dictionary<string, string>
                        {
                            { IdCatFormaPago, venta.IdCatFormaPago },
                            { IdMetodosPago, metodoPago.IdMetodosPago.ToString() },
                            { IdClientesMetodoPago, metodoPago.IdClientes.ToString() },
                            { IdClienteTipoContratante, venta.IdClienteTipoContratante.ToString() },
                            { IdClienteTipoTitular, venta.IdClienteTipoTitular.ToString() }
                        });
                }
            }
            else
            {
                _loggerEventGrid.Warning(
                    "No se encontró el método de pago con IdCatFormaPago de Ventas",
                    new Dictionary<string, string>
                    {
                        { IdCatFormaPago, venta.IdCatFormaPago }
                    });
            }
        }

        // Fallback: buscar métodos de pago del cliente contratante (o titular si no hay del contratante)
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
    /// Soporta dos formatos:
    /// 1. Tarjeta de crédito: {"NumeroTarjeta":"...","TitularTarjeta":"...","FechaExpiracion":"...","TipoTarjeta":"...","Ultimos4Digitos":"..."}
    /// 2. Cuenta bancaria: {"NombreBanco":"...","NumeroCuenta":"...","TipoCuenta":"...","Ultimos4Digitos":"..."}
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

            var idTipoPago = ExtraerIdTipoPago(root);
            var (tipoCuenta, numeroCuenta) = ExtraerDatosCuenta(root);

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
                    { IdPlan, idPlan.ToString() },
                    { IdEmpresa, idEmpresa.Value.ToString() }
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

        // 2. Obtener idEmpresa (IdAffinity) desde CompaniaNegocio usando gRPC
        var idEmpresaNullable = await ObtenerIdEmpresaDesdeCompaniaAsync(request.IdVentas, venta.IdCompania, cancellationToken);
        
        if (!idEmpresaNullable.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo obtener el IdEmpresa (IdAffinity) desde CompaniaNegocio para la venta {request.IdVentas}.");
        }

        int idEmpresa = idEmpresaNullable.Value;

        // 3. Consultar catálogo de planes-con-precios para determinar si es bien o persona y obtener nombre del plan
        (bool esPersona, string? nombrePlanDesdeCatalogo) = await ObtenerTipoPlanYNombreDesdeCatalogoAsync(
            (long)idEmpresa, 
            venta.IdGrupoProducto, 
            venta.IdPlan, 
            cancellationToken);
        
        LogTipoPlanDeterminado(venta, idEmpresa, esPersona, nombrePlanDesdeCatalogo);

        // 4-9. Obtener todos los datos necesarios para el registro
        var datosRegistro = await ObtenerDatosParaRegistroAsync(venta, cancellationToken);

        // 10. Registrar en Affinity (persona o bienes) para obtener número de certificado y id de contrato
        (string? numeroCertificado, long? idContratoAffinity) = await RegistrarEnAffinitySegunTipoAsync(
            esPersona, venta, datosRegistro, cancellationToken);

        // 11. Obtener nombre del plan (usar el del catálogo o fallback)
        var nombrePlan = nombrePlanDesdeCatalogo ?? await ObtenerNombrePlanAsync(venta.IdPlan, (int?)idEmpresa, cancellationToken);

        // 12. Construir el request enriquecido
        return ConstruirRequestEnriquecidoConRegistro(
            request, venta, idEmpresa, datosRegistro, numeroCertificado, 
            idContratoAffinity, nombrePlan, idUsuario);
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
            var response = await ConsultarPlanesConPreciosAsync(httpClient, idSponsor, idGrupoProducto, idPlan, cancellationToken);
            
            if (response == null)
            {
                return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, cancellationToken, null);
            }

            var planesResponse = DeserializarRespuestaPlanesConPrecios(response, idSponsor, idGrupoProducto, idPlan);
            if (planesResponse == null)
            {
                return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, cancellationToken, null);
            }

            return await ProcesarRespuestaPlanesConPreciosAsync(planesResponse!.Value, idSponsor, idGrupoProducto, idPlan, cancellationToken);
        }
        catch (HttpRequestException httpEx)
        {
            _loggerEventGrid.Error(
                "El servicio de catálogos no está disponible (HTTP error) al consultar planes-con-precios. Usando fallback",
                httpEx,
                new Dictionary<string, string>
                {
                    { IdSponsor, idSponsor.ToString() },
                    { IdGrupoProducto, idGrupoProducto.ToString() },
                    { IdPlan, idPlan.ToString() }
                });
            
            return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, cancellationToken, null);
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error inesperado al consultar planes-con-precios. Usando fallback",
                ex,
                new Dictionary<string, string>
                {
                    { IdSponsor, idSponsor.ToString() },
                    { IdGrupoProducto, idGrupoProducto.ToString() },
                    { IdPlan, idPlan.ToString() }
                });
            
            return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, cancellationToken, null);
        }
    }

    /// <summary>
    /// Consulta el endpoint de planes-con-precios
    /// </summary>
    private async Task<string?> ConsultarPlanesConPreciosAsync(
        HttpClient httpClient,
        long idSponsor,
        int idGrupoProducto,
        int idPlan,
        CancellationToken cancellationToken)
    {
        var requestBody = new
        {
            idSponsor = idSponsor,
            idGruposProducto = new[] { (long)idGrupoProducto }
        };

        var jsonBody = JsonSerializer.Serialize(requestBody);
        var content = new StringContent(jsonBody, Encoding.UTF8, ApplicationJson);

        var response = await httpClient.PostAsync("/api/catalogos/v1/catalogo/planes-con-precios", content, cancellationToken);
        
        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync(cancellationToken);
            _loggerEventGrid.Warning(
                $"El servicio de catálogos retornó un error HTTP {(int)response.StatusCode} al consultar planes-con-precios",
                new Dictionary<string, string>
                {
                    { StatusCode, ((int)response.StatusCode).ToString() },
                    { ErrorContent, errorContent },
                    { IdSponsor, idSponsor.ToString() },
                    { IdGrupoProducto, idGrupoProducto.ToString() },
                    { IdPlan, idPlan.ToString() }
                });
            return null;
        }

        var responseContent = await response.Content.ReadAsStringAsync(cancellationToken);
        
        if (string.IsNullOrWhiteSpace(responseContent))
        {
            _loggerEventGrid.Warning(
                "El servicio de catálogos retornó una respuesta vacía desde planes-con-precios",
                new Dictionary<string, string>
                {
                    { IdSponsor, idSponsor.ToString() },
                    { IdGrupoProducto, idGrupoProducto.ToString() },
                    { IdPlan, idPlan.ToString() }
                });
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
            return JsonSerializer.Deserialize<JsonElement>(responseContent);
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta JSON del catálogo planes-con-precios",
                jsonEx,
                new Dictionary<string, string>
                {
                    { IdSponsor, idSponsor.ToString() },
                    { IdGrupoProducto, idGrupoProducto.ToString() },
                    { IdPlan, idPlan.ToString() },
                    { ResponseContent, responseContent.Length > 500 ? string.Concat(responseContent.AsSpan(0, 500), "...") : responseContent }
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
        int idGrupoProducto,
        int idPlan,
        CancellationToken cancellationToken)
    {
        var planesArray = ExtraerArrayPlanes(planesResponse);
        var resultado = BuscarPlanEnPlanesConPrecios(planesArray, idPlan);

        if (resultado.encontrado && resultado.esPersona.HasValue)
        {
            bool esPersonaValue = resultado.esPersona.Value;
            _loggerEventGrid.Info(
                $"Tipo de plan determinado desde planes-con-precios: esPersona = {esPersonaValue}",
                new Dictionary<string, string>
                {
                    { IdSponsor, idSponsor.ToString() },
                    { IdGrupoProducto, idGrupoProducto.ToString() },
                    { IdPlan, idPlan.ToString() },
                    { EsPersona, esPersonaValue.ToString() },
                    { NombrePlan, resultado.nombrePlan ?? ValoresAdicionales.Null }
                });
            return (esPersonaValue, resultado.nombrePlan);
        }
        else if (resultado.encontrado && !resultado.esPersona.HasValue)
        {
            return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, cancellationToken, resultado.nombrePlan);
        }

        // Si no encontramos el plan, usar fallback
        _loggerEventGrid.Warning(
            "Plan no encontrado en planes-con-precios, usando fallback",
            new Dictionary<string, string>
            {
                { IdSponsor, idSponsor.ToString() },
                { IdGrupoProducto, idGrupoProducto.ToString() },
                { IdPlan, idPlan.ToString() }
            });
        
        return await ManejarFallbackTipoPlanAsync(idSponsor, idPlan, cancellationToken, null);
    }

    /// <summary>
    /// Maneja el fallback cuando no se puede determinar el tipo de plan desde planes-con-precios
    /// </summary>
    private async Task<(bool esPersona, string? nombrePlan)> ManejarFallbackTipoPlanAsync(
        long idSponsor,
        int idPlan,
        CancellationToken cancellationToken,
        string? nombrePlanDesdeCatalogo)
    {
        if (nombrePlanDesdeCatalogo != null)
        {
            _loggerEventGrid.Warning(
                "Plan encontrado en planes-con-precios pero no se pudo determinar el tipo, usando fallback",
                new Dictionary<string, string>
                {
                    { IdSponsor, idSponsor.ToString() },
                    { IdPlan, idPlan.ToString() },
                    { NombrePlan, nombrePlanDesdeCatalogo }
                });
        }

        var esPersona = await DeterminarTipoPlanAsync(idSponsor, 0, idPlan, cancellationToken);
        return (esPersona, nombrePlanDesdeCatalogo);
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
    /// </summary>
    private async Task<int?> ObtenerIdEmpresaDesdeCompaniaAsync(Guid idVentas, Guid idCompania, CancellationToken cancellationToken)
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
                "No se pudo obtener IdAffinity desde CompaniaNegocio mediante gRPC",
                new Dictionary<string, string>
                {
                    { IdVentas, idVentas.ToString() },
                    { IdCompania, idCompania.ToString() },
                    { StatusCode, ex.StatusCode.ToString() }
                });
        }

        _loggerEventGrid.Warning(
            "No se encontró IdAffinity del Sponsor",
            new Dictionary<string, string>
            {
                { IdVentas, idVentas.ToString() },
                { "IdCompania", idCompania.ToString() }
            });
        return null;
    }

    /// <summary>
    /// Registra el log del tipo de plan determinado
    /// </summary>
    private void LogTipoPlanDeterminado(Venta venta, int idEmpresa, bool esPersona, string? nombrePlanDesdeCatalogo)
    {
        _loggerEventGrid.Info(
            "Tipo de plan determinado para generar certificado",
            new Dictionary<string, string>
            {
                { IdVentas, venta.IdVentas.ToString() },
                { IdPlan, venta.IdPlan.ToString() },
                { IdGrupoProducto, venta.IdGrupoProducto.ToString() },
                { IdSponsor, idEmpresa.ToString() },
                { EsPersona, esPersona.ToString() },
                { NombrePlan, nombrePlanDesdeCatalogo ?? ValoresAdicionales.Null }
            });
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
        var (idTipoPago, tipoCuenta, numeroCuenta) = ExtraerDatosMetodoPago(metodoPagoActivo);
        var idTipoCliente = CalcularIdTipoCliente(venta);
        var clienteTitular = await _repositorios.ClienteRepositorio.ObtenerPorIdAsync(
            venta.IdClienteTipoTitular, cancellationToken);

        return new DatosRegistroAffinity
        {
            DatosTitular = datosTitular,
            IntervinienteFacturacion = intervinienteFacturacion,
            MetodoPagoActivo = metodoPagoActivo,
            IdTipoPago = idTipoPago,
            TipoCuenta = tipoCuenta,
            NumeroCuenta = numeroCuenta,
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
    private GenerarCertificadoRequest ConstruirRequestEnriquecidoConRegistro(
        GenerarCertificadoDesdeVentaRequest request,
        Venta venta,
        int idEmpresa,
        DatosRegistroAffinity datosRegistro,
        string? numeroCertificado,
        long? idContratoAffinity,
        string? nombrePlan,
        Guid? idUsuario)
    {
        var numeroPoliza = idContratoAffinity?.ToString();

        return new GenerarCertificadoRequest(
            idEmpresa: idEmpresa,
            idTipoCliente: datosRegistro.IdTipoCliente,
            idPlan: venta.IdPlan,
            idTipoPago: datosRegistro.IdTipoPago,
            NombresCompletos: datosRegistro.DatosTitular.NombresCompletos,
            SoloNombres: datosRegistro.DatosTitular.Nombres,
            SoloApellidos: datosRegistro.DatosTitular.Apellidos,
            NumeroIdentificacion: datosRegistro.DatosTitular.NumeroIdentificacion,
            TipoIdentificacion: datosRegistro.DatosTitular.TipoIdentificacion,
            TipoIdentificacion2: datosRegistro.DatosTitular.TipoIdentificacion2,
            NumeroIdentificacion2: datosRegistro.IntervinienteFacturacion?.NumeroIdentificacion,
            FechaNacimiento: datosRegistro.DatosTitular.FechaNacimiento,
            NombrePlan: nombrePlan,
            NumeroPoliza: numeroPoliza,
            PrecioMensual: venta.Monto,
            HtmlCoberturas: null, // Se obtiene automáticamente en GenerarCertificadoCasoDeUso
            TipoCuenta: datosRegistro.TipoCuenta,
            NumeroCuenta: datosRegistro.NumeroCuenta,
            DirectorioBase: null, // Se obtiene automáticamente del servicio de imágenes
            EstadoVentaCodigo: venta.IdCatEstado,
            NumeroCertificado: numeroCertificado,
            IdVentas: request.IdVentas,
            IdGeneradoPorUsuario: idUsuario, // Se obtiene del token del usuario
            IdContratoAffinity: idContratoAffinity.HasValue && idContratoAffinity.Value <= int.MaxValue && idContratoAffinity.Value >= int.MinValue 
                ? (int?)idContratoAffinity.Value 
                : null
        );
    }

    /// <summary>
    /// Clase auxiliar para agrupar datos necesarios para el registro en Affinity
    /// </summary>
    private class DatosRegistroAffinity
    {
        public DatosCliente DatosTitular { get; set; } = null!;
        public Interviniente? IntervinienteFacturacion { get; set; }
        public MetodoPagoCliente? MetodoPagoActivo { get; set; }
        public long IdTipoPago { get; set; }
        public string? TipoCuenta { get; set; }
        public string? NumeroCuenta { get; set; }
        public int IdTipoCliente { get; set; }
        public Cliente? ClienteTitular { get; set; }
    }

    /// <summary>
    /// Busca el plan en una variante (mensual/anual) por planId
    /// </summary>
    private static bool BuscarPlanEnVariante(JsonElement variante, int idPlanBuscado)
    {
        if (!variante.TryGetProperty(ClavesJson.PlanId, out var planIdElement))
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
        var catalogosBaseUrl = _configuration[CatalogosApiBaseUrl];
        if (string.IsNullOrWhiteSpace(catalogosBaseUrl))
        {
            throw new InvalidOperationException($"La configuración '{CatalogosApiBaseUrl}' no está definida");
        }

        var httpClient = _httpClientFactory.CreateClient();
        httpClient.BaseAddress = new Uri(catalogosBaseUrl);
        httpClient.Timeout = TimeSpan.FromSeconds(30);
        return httpClient;
    }

    /// <summary>
    /// Extrae el array de planes/productos de la respuesta JSON del servicio de catálogos
    /// Soporta múltiples estructuras: data.planes, data.productos, data (array), datos.planes, datos.productos, datos (array)
    /// </summary>
    private static JsonElement? ExtraerArrayPlanes(JsonElement planesResponse)
    {
        // Intentar estructura POST (data.planes o data.productos)
        var resultadoData = ExtraerArrayPlanesDesdeData(planesResponse);
        if (resultadoData.HasValue)
            return resultadoData.Value;

        // También intentar con "datos" (versión en español)
        return ExtraerArrayPlanesDesdeDatos(planesResponse);
    }

    /// <summary>
    /// Extrae el array de planes desde la propiedad "data"
    /// </summary>
    private static JsonElement? ExtraerArrayPlanesDesdeData(JsonElement planesResponse)
    {
        if (!planesResponse.TryGetProperty(ClavesJson.Data, out var dataElement))
            return null;

        // Buscar data.productos (estructura de planes-con-precios)
        if (dataElement.TryGetProperty(ClavesJson.Productos, out var productosElement) && 
            productosElement.ValueKind == JsonValueKind.Array)
        {
            return productosElement;
        }
        // Buscar data.planes (estructura alternativa)
        if (dataElement.TryGetProperty(ClavesJson.Planes, out var planesElement) && 
            planesElement.ValueKind == JsonValueKind.Array)
        {
            return planesElement;
        }
        // Intentar estructura GET (data es array directamente)
        if (dataElement.ValueKind == JsonValueKind.Array)
        {
            return dataElement;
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

        // Buscar datos.productos
        if (datosElement.TryGetProperty(ClavesJson.Productos, out var productosElementDatos) && 
            productosElementDatos.ValueKind == JsonValueKind.Array)
        {
            return productosElementDatos;
        }
        // Buscar datos.planes
        if (datosElement.TryGetProperty(ClavesJson.Planes, out var planesElementDatos) && 
            planesElementDatos.ValueKind == JsonValueKind.Array)
        {
            return planesElementDatos;
        }
        // Intentar estructura GET (datos es array directamente)
        if (datosElement.ValueKind == JsonValueKind.Array)
        {
            return datosElement;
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
            if (plan.TryGetProperty(ClavesJson.Id, out var planIdElement))
            {
                planId = planIdElement.GetInt64();
            }
            else if (plan.TryGetProperty(ClavesJson.PlanIdAlt, out var planIdElement2))
            {
                planId = planIdElement2.GetInt64();
            }

            if (planId.HasValue && planId.Value == (long)idPlan)
            {
                string? nombrePlan = null;
                if (plan.TryGetProperty(ClavesJson.NombrePlan, out var nombrePlanElement))
                {
                    nombrePlan = nombrePlanElement.GetString();
                }
                else if (plan.TryGetProperty(ClavesJson.Nombre, out var nombreElement))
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
                // Esto permitirá que el fallback intente determinar el tipo
                return (true, null, nombrePlan);
            }
        }
        return (false, null, null);
    }

    /// <summary>
    /// Busca el tipo de plan (persona/bienes) en diferentes ubicaciones del elemento plan JSON
    /// </summary>
    private static bool? BuscarTipoPlanEnPlan(JsonElement plan)
    {
        // Buscar plan_product_type_name en metadata
        var resultadoMetadata = BuscarTipoPlanEnMetadata(plan);
        if (resultadoMetadata.HasValue)
            return resultadoMetadata.Value;

        // Buscar plan_product_type_name directamente en el plan
        var resultadoPlanProductType = BuscarTipoPlanPorPlanProductTypeName(plan);
        if (resultadoPlanProductType.HasValue)
            return resultadoPlanProductType.Value;

        // Buscar tipoCliente directamente en el plan
        var resultadoTipoCliente = BuscarTipoPlanPorTipoCliente(plan);
        if (resultadoTipoCliente.HasValue)
            return resultadoTipoCliente.Value;

        // Buscar tipoProducto directamente en el plan
        return BuscarTipoPlanPorTipoProducto(plan);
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
    /// Busca el plan en las variantes mensual y anual de un elemento contenido/estructura
    /// </summary>
    private static (bool encontrado, bool? esPersona, string? nombrePlan) BuscarPlanEnVariantesContenido(
        JsonElement contenidoElement, 
        int idPlan, 
        string? tipoProductoSuperior, 
        string? nombrePlanSuperior)
    {
        if (contenidoElement.TryGetProperty(ClavesJson.Mensual, out var mensualElement))
        {
            if (BuscarPlanEnVariante(mensualElement, idPlan))
            {
                var nombrePlan = mensualElement.TryGetProperty(ClavesJson.NombrePlan, out var nombreVariante) 
                    ? nombreVariante.GetString() 
                    : nombrePlanSuperior;
                return (true, tipoProductoSuperior?.Equals(ValoresTipoPlan.Persona, StringComparison.OrdinalIgnoreCase) == true, nombrePlan);
            }
        }
        else if (contenidoElement.TryGetProperty(ClavesJson.Anual, out var anualElement))
        {
            if (BuscarPlanEnVariante(anualElement, idPlan))
            {
                var nombrePlan = anualElement.TryGetProperty(ClavesJson.NombrePlan, out var nombreVariante) 
                    ? nombreVariante.GetString() 
                    : nombrePlanSuperior;
                return (true, tipoProductoSuperior?.Equals(ValoresTipoPlan.Persona, StringComparison.OrdinalIgnoreCase) == true, nombrePlan);
            }
        }
        
        return (false, null, null);
    }

    /// <summary>
    /// Convierte un IdAffinity de long a int, validando el rango
    /// </summary>
    private int? ConvertirIdAffinityLongAInt(long idAffinityLong, string codigoProvincia)
    {
        if (idAffinityLong > int.MaxValue || idAffinityLong < int.MinValue)
        {
            _loggerEventGrid.Warning(
                $"IdAffinity fuera del rango de int: {idAffinityLong}",
                new Dictionary<string, string>
                {
                    { CodigoProvincia, codigoProvincia },
                    { ClavesLogging.IdAffinityLong, idAffinityLong.ToString() }
                });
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
    private int? BuscarProvinciaPorCodigo(string? codeValue, string codigoNormalizado, string codigoProvincia, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(codeValue))
        {
            return null;
        }

        var codeNormalizado = codeValue.Trim().ToUpperInvariant();
        if (codeNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            LogProvinciaEncontradaPorCodigo(codigoProvincia, idAffinity, codeValue, codeNormalizado);
            return idAffinity;
        }
        
        // Log detallado para debugging cuando no coincide
        if (EsCodigoPic(codigoNormalizado, codeNormalizado))
        {
            LogComparacionCodigoNoCoincidio(codigoProvincia, codigoNormalizado, codeValue, codeNormalizado, idAffinity);
        }
        
        return null;
    }

    /// <summary>
    /// Registra cuando se encuentra una provincia por código
    /// </summary>
    private void LogProvinciaEncontradaPorCodigo(string codigoProvincia, int idAffinity, string codeValue, string codeNormalizado)
    {
        _loggerEventGrid.Warning(
            $"Provincia encontrada por código: '{codigoProvincia}' -> id: {idAffinity}",
            new Dictionary<string, string>
            {
                { CodigoProvincia, codigoProvincia },
                { IdAffinity, idAffinity.ToString() },
                { ClavesLogging.CodeEncontrado, codeValue },
                { ClavesLogging.CodeNormalizado, codeNormalizado },
                { ClavesLogging.CodigoBuscadoNormalizado, codeNormalizado }
            });
    }

    /// <summary>
    /// Verifica si el código es PIC o contiene PIC
    /// </summary>
    private static bool EsCodigoPic(string codigoNormalizado, string codeNormalizado)
    {
        return codigoNormalizado == CodigosProvincia.Pic || codeNormalizado.Contains(CodigosProvincia.Pic, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Registra cuando la comparación de código no coincide
    /// </summary>
    private void LogComparacionCodigoNoCoincidio(string codigoProvincia, string codigoNormalizado, string codeValue, string codeNormalizadoEncontrado, int idAffinity)
    {
        _loggerEventGrid.Warning(
            $"Comparación de código no coincidió: buscado='{codigoNormalizado}' vs encontrado='{codeNormalizadoEncontrado}'",
            new Dictionary<string, string>
            {
                { ClavesLogging.CodigoBuscado, codigoProvincia },
                { ClavesLogging.CodigoBuscadoNormalizado, codigoNormalizado },
                { ClavesLogging.CodeEncontrado, codeValue ?? string.Empty },
                { ClavesLogging.CodeNormalizado, codeNormalizadoEncontrado },
                { ClavesLogging.IdProvincia, idAffinity.ToString() }
            });
    }

    /// <summary>
    /// Busca una provincia por nombre y retorna su ID si se encuentra
    /// </summary>
    private int? BuscarProvinciaPorNombre(string? nameValue, string codigoNormalizado, string codigoProvincia, int idAffinity)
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
            _loggerEventGrid.Info(
                $"Provincia encontrada por nombre: '{codigoProvincia}' -> IdAffinity: {idAffinity}",
                new Dictionary<string, string>
                {
                    { CodigoProvincia, codigoProvincia },
                    { IdAffinity, idAffinity.ToString() },
                    { ClavesLogging.NameEncontrado, nameValue }
                });
            return idAffinity;
        }
        
        return null;
    }


    /// <summary>
    /// Convierte un IdAffinity de ciudad de long a int, validando el rango
    /// </summary>
    private int? ConvertirIdCiudadLongAInt(long idCiudadLong, string codigoCiudad)
    {
        if (idCiudadLong > int.MaxValue || idCiudadLong < int.MinValue)
        {
            _loggerEventGrid.Warning(
                $"IdAffinity de ciudad fuera del rango de int: {idCiudadLong}",
                new Dictionary<string, string>
                {
                    { CodigoCiudad, codigoCiudad },
                    { ClavesLogging.IdCiudadLong, idCiudadLong.ToString() }
                });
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
    private int? BuscarCiudadPorCodigo(string? codeValue, string codigoNormalizado, string codigoCiudad, int provinciaIdAffinity, int idValue)
    {
        if (string.IsNullOrWhiteSpace(codeValue))
        {
            return null;
        }

        var codeNormalizadoEncontrado = codeValue.Trim().ToUpperInvariant();
        if (codeNormalizadoEncontrado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            _loggerEventGrid.Info(
                $"Ciudad encontrada por código: '{codigoCiudad}' -> id: {idValue}",
                new Dictionary<string, string>
                {
                    { CodigoCiudad, codigoCiudad },
                    { IdAffinity, idValue.ToString() },
                    { ClavesLogging.CodeEncontrado, codeValue ?? string.Empty },
                    { ProvinciaIdAffinity, provinciaIdAffinity.ToString() }
                });
            return idValue;
        }
        
        return null;
    }

    /// <summary>
    /// Busca una ciudad por nombre y retorna su ID si se encuentra
    /// </summary>
    private int? BuscarCiudadPorNombre(string? nameValue, string codigoNormalizado, string codigoCiudad, int provinciaIdAffinity, int idValue)
    {
        if (string.IsNullOrWhiteSpace(nameValue))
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
                    { IdAffinity, idValue.ToString() },
                    { ClavesLogging.NameEncontrado, nameValue },
                    { ProvinciaIdAffinity, provinciaIdAffinity.ToString() }
                });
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
            var content = new StringContent(jsonBody, Encoding.UTF8, ApplicationJson);

            var response = await httpClient.PostAsync("/api/catalogos/v1/catalogo/planes", content, cancellationToken);
            
            var (responseContent, usarGetSinFiltro) = await ProcesarRespuestaPostPlanesAsync(
                response, idSponsor, idProducto, idPlan, cancellationToken);

            // Si necesitamos usar GET sin filtro (porque el POST falló con "No se encontraron resultados")
            var contenidoFinal = await ObtenerContenidoConGetSiEsNecesarioAsync(
                httpClient, usarGetSinFiltro, responseContent, idSponsor, idProducto, idPlan, cancellationToken);

            // Validar que el contenido no esté vacío antes de deserializar
            if (string.IsNullOrWhiteSpace(contenidoFinal))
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

            var planesResponse = DeserializarRespuestaPlanes(contenidoFinal, idSponsor, idProducto, idPlan);
            var esPersonaEncontrado = BuscarTipoPlanEnRespuesta(planesResponse, idPlan);

            // Si el POST fue exitoso pero no encontramos el plan, intentar GET sin filtro
            if (!usarGetSinFiltro && !esPersonaEncontrado.HasValue && response.IsSuccessStatusCode)
            {
                esPersonaEncontrado = await BuscarPlanConGetSinFiltroAsync(
                    httpClient, idSponsor, idProducto, idPlan, cancellationToken);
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
                    { IdProducto, idProducto.ToString() },
                    { IdPlan, idPlan.ToString() }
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
                    { IdProducto, idProducto.ToString() },
                    { IdPlan, idPlan.ToString() },
                    { ClavesLogging.HttpError, httpEx.Message }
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
                    { IdProducto, idProducto.ToString() },
                    { IdPlan, idPlan.ToString() }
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
                    { IdProducto, idProducto.ToString() },
                    { IdPlan, idPlan.ToString() }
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
                    { IdProducto, idProducto.ToString() },
                    { IdPlan, idPlan.ToString() }
                });
            // Por defecto, asumir que es persona
            return true;
        }
    }

    /// <summary>
    /// Procesa la respuesta POST del servicio de catálogos para obtener planes
    /// </summary>
    private async Task<(string responseContent, bool usarGetSinFiltro)> ProcesarRespuestaPostPlanesAsync(
        HttpResponseMessage response,
        long idSponsor,
        int idProducto,
        int idPlan,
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
            LogWarningSinResultados(idSponsor, idProducto, idPlan);
            return (string.Empty, true);
        }

        // Para otros errores, lanzar excepción normalmente
        LanzarExcepcionErrorHttp(response, errorContent, idSponsor, idProducto, idPlan);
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
    /// Registra un warning cuando no se encuentran resultados
    /// </summary>
    private void LogWarningSinResultados(long idSponsor, int idProducto, int idPlan)
    {
        _loggerEventGrid.Warning(
            "No se encontraron resultados con filtro de productos, intentando GET sin filtro",
            new Dictionary<string, string>
            {
                { IdSponsor, idSponsor.ToString() },
                { IdProducto, idProducto.ToString() },
                { IdPlan, idPlan.ToString() }
            });
    }

    /// <summary>
    /// Lanza una excepción para errores HTTP del servicio de catálogos
    /// </summary>
    private void LanzarExcepcionErrorHttp(
        HttpResponseMessage response, 
        string errorContent, 
        long idSponsor, 
        int idProducto, 
        int idPlan)
    {
        var exception = new InvalidOperationException(
            $"Error al consultar catálogo de planes: HTTP {(int)response.StatusCode}. " +
            $"El servicio de catálogos puede no estar disponible o estar experimentando problemas. " +
            $"Verifique que el servicio 'saludsa-catalogos-api' esté ejecutándose correctamente. " +
            $"Detalles: {errorContent}");
        _loggerEventGrid.Error(
            $"El servicio de catálogos retornó un error HTTP {(int)response.StatusCode}",
            exception,
            new Dictionary<string, string>
            {
                { StatusCode, ((int)response.StatusCode).ToString() },
                { ErrorContent, errorContent },
                { IdSponsor, idSponsor.ToString() },
                { IdProducto, idProducto.ToString() },
                { IdPlan, idPlan.ToString() }
            });
        throw exception;
    }

    /// <summary>
    /// Obtiene el contenido usando GET si es necesario (cuando POST falló)
    /// </summary>
    private async Task<string> ObtenerContenidoConGetSiEsNecesarioAsync(
        HttpClient httpClient,
        bool usarGetSinFiltro,
        string responseContent,
        long idSponsor,
        int idProducto,
        int idPlan,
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
            _loggerEventGrid.Error(
                $"El servicio de catálogos retornó un error HTTP {(int)getResponse.StatusCode} en GET sin filtro",
                null,
                new Dictionary<string, string>
                {
                    { StatusCode, ((int)getResponse.StatusCode).ToString() },
                    { ErrorContent, getErrorContent },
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
        
        return await getResponse.Content.ReadAsStringAsync(cancellationToken);
    }

    /// <summary>
    /// Deserializa la respuesta JSON del servicio de catálogos
    /// </summary>
    private JsonElement DeserializarRespuestaPlanes(string responseContent, long idSponsor, int idProducto, int idPlan)
    {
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
                    { IdSponsor, idSponsor.ToString() },
                    { IdProducto, idProducto.ToString() },
                    { IdPlan, idPlan.ToString() },
                    { ResponseContent, responseContent.Length > 500 ? string.Concat(responseContent.AsSpan(0, 500), "...") : responseContent }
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
    private bool? BuscarTipoPlanEnRespuesta(JsonElement planesResponse, int idPlan)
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
        _loggerEventGrid.Warning(
            "Plan no encontrado en respuesta filtrada por productos, intentando GET sin filtro",
            new Dictionary<string, string>
            {
                { IdSponsor, idSponsor.ToString() },
                { IdProducto, idProducto.ToString() },
                { IdPlan, idPlan.ToString() }
            });
        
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

        try
        {
            var respuesta = await _grpcClientes.CatalogosGrpcClient.ObtenerProvinciasAsync<AffinityDtos.ProvinciaDto>(cancellationToken);
            if (!respuesta.Exito || respuesta.Datos == null || respuesta.Datos.Count == 0)
            {
                _loggerEventGrid.Warning(
                    MensajesLogging.NoSePudoObtenerProvincias,
                    new Dictionary<string, string>
                    {
                        { CodigoProvincia, codigoProvincia },
                        { ClavesLogging.Exito, respuesta.Exito.ToString() },
                        { ClavesLogging.DatosEsNull, (respuesta.Datos == null).ToString() },
                        { ClavesLogging.CantidadDatos, respuesta.Datos?.Count.ToString() ?? "0" }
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
                    { ClavesLogging.CodigoNormalizado, codigoNormalizado },
                    { "TotalProvincias", respuesta.Datos.Count.ToString() }
                });

            // Iterar sobre la lista de provincias
            // El campo 'id' que viene del catálogo ES el IdAffinity que necesitamos
            // Nota: El JSON puede venir con 'id' como long, pero Affinity espera int en los requests
            return BuscarProvinciaEnLista(respuesta.Datos, codigoNormalizado, codigoProvincia);
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            _loggerEventGrid.Warning(
                MensajesLogging.ServicioCatalogosNoDisponibleGrpc,
                new Dictionary<string, string>
                {
                    { CodigoProvincia, codigoProvincia },
                    { StatusCode, rpcEx.StatusCode.ToString() },
                    { StatusDetail, rpcEx.Status.Detail ?? string.Empty }
                });
            return null;
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error(
                "Error al deserializar respuesta JSON del catálogo de provincias",
                jsonEx,
                new Dictionary<string, string> { { CodigoProvincia, codigoProvincia } });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLogging.ErrorConvertirCodigoProvincia,
                ex,
                new Dictionary<string, string> { { CodigoProvincia, codigoProvincia } });
            return null;
        }
    }

    /// <summary>
    /// Busca una provincia en la lista de provincias del catálogo
    /// </summary>
    private int? BuscarProvinciaEnLista(
        List<AffinityDtos.ProvinciaDto> provincias,
        string codigoNormalizado,
        string codigoProvincia)
    {
        var provinciasEncontradas = new List<string>();

        foreach (var provincia in provincias)
        {
            var idAffinity = ConvertirIdAffinityLongAInt(provincia.Id, codigoProvincia);
            if (!idAffinity.HasValue)
            {
                continue;
            }

            AgregarProvinciaParaLogging(provincia, idAffinity.Value, provinciasEncontradas);

            var resultadoPorCodigo = BuscarProvinciaPorCodigo(provincia.Code, codigoNormalizado, codigoProvincia, idAffinity.Value);
            if (resultadoPorCodigo.HasValue)
            {
                return resultadoPorCodigo.Value;
            }

            var resultadoPorNombre = BuscarProvinciaPorNombre(provincia.Name, codigoNormalizado, codigoProvincia, idAffinity.Value);
            if (resultadoPorNombre.HasValue)
            {
                return resultadoPorNombre.Value;
            }
        }

        LogWarningProvinciaNoEncontrada(codigoProvincia, provinciasEncontradas);
        return null;
    }

    /// <summary>
    /// Registra warning cuando no se encontró la provincia
    /// </summary>
    private void LogWarningProvinciaNoEncontrada(string codigoProvincia, List<string> provinciasEncontradas)
    {
        _loggerEventGrid.Warning(
            $"No se encontró provincia '{codigoProvincia}' en el catálogo de Affinity",
            new Dictionary<string, string>
            {
                { CodigoProvincia, codigoProvincia },
                { ClavesLogging.ProvinciasDisponibles, provinciasEncontradas != null && provinciasEncontradas.Count > 0 
                    ? string.Join("; ", provinciasEncontradas.Take(10)) 
                    : string.Empty },
                { ClavesLogging.TotalProvincias, (provinciasEncontradas?.Count ?? 0).ToString() }
            });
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
                    MensajesLogging.NoSePudoObtenerCiudades,
                    new Dictionary<string, string>
                    {
                        { CodigoCiudad, codigoCiudad },
                        { ProvinciaIdAffinity, provinciaIdAffinity.ToString() },
                        { ClavesLogging.Exito, respuesta.Exito.ToString() },
                        { ClavesLogging.DatosEsNull, (respuesta.Datos == null).ToString() },
                        { ClavesLogging.CantidadDatos, respuesta.Datos?.Count.ToString() ?? "0" }
                    });
                return null;
            }

            var codigoNormalizado = codigoCiudad.Trim().ToUpperInvariant();

            _loggerEventGrid.Warning(
                $"Iniciando búsqueda de ciudad en catálogo: código recibido = '{codigoCiudad}', normalizado = '{codigoNormalizado}', provinciaId = {provinciaIdAffinity}, total ciudades = {respuesta.Datos.Count}",
                new Dictionary<string, string>
                {
                    { CodigoCiudad, codigoCiudad },
                    { ClavesLogging.CodigoNormalizado, codigoNormalizado },
                    { ProvinciaIdAffinity, provinciaIdAffinity.ToString() },
                    { "TotalCiudades", respuesta.Datos.Count.ToString() }
                });

            // Buscar por código o nombre
            // Nota: El JSON puede venir con 'id' como long, pero Affinity espera int en los requests
            var resultado = BuscarCiudadEnLista(respuesta.Datos, codigoNormalizado, codigoCiudad, provinciaIdAffinity);
            if (resultado.HasValue)
            {
                return resultado.Value;
            }

            LogWarningCiudadNoEncontrada(codigoCiudad, provinciaIdAffinity);
            return null;
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            _loggerEventGrid.Warning(
                MensajesLogging.ServicioCatalogosNoDisponibleGrpc,
                new Dictionary<string, string>
                {
                    { CodigoCiudad, codigoCiudad },
                    { ProvinciaIdAffinity, provinciaIdAffinity.ToString() },
                    { StatusCode, rpcEx.StatusCode.ToString() },
                    { StatusDetail, rpcEx.Status.Detail ?? string.Empty }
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
                    { CodigoCiudad, codigoCiudad },
                    { ProvinciaIdAffinity, provinciaIdAffinity.ToString() }
                });
            return null;
        }
        catch (Exception ex)
        {
            LogErrorConvertirCodigoCiudad(codigoCiudad, provinciaIdAffinity, ex);
            return null;
        }
    }

    /// <summary>
    /// Busca una ciudad en la lista de ciudades del catálogo
    /// </summary>
    private int? BuscarCiudadEnLista(
        List<AffinityDtos.CiudadDto> ciudades,
        string codigoNormalizado,
        string codigoCiudad,
        int provinciaIdAffinity)
    {
        var ciudadesEncontradas = new List<string>();

        foreach (var ciudad in ciudades)
        {
            var idValue = ConvertirIdCiudadLongAInt(ciudad.Id, codigoCiudad);
            if (!idValue.HasValue)
            {
                continue;
            }

            AgregarCiudadParaLogging(ciudad, idValue.Value, ciudadesEncontradas);

            var resultadoPorCodigo = BuscarCiudadPorCodigo(ciudad.Code, codigoNormalizado, codigoCiudad, provinciaIdAffinity, idValue.Value);
            if (resultadoPorCodigo.HasValue)
            {
                return resultadoPorCodigo.Value;
            }

            var resultadoPorNombre = BuscarCiudadPorNombre(ciudad.Name, codigoNormalizado, codigoCiudad, provinciaIdAffinity, idValue.Value);
            if (resultadoPorNombre.HasValue)
            {
                return resultadoPorNombre.Value;
            }
        }

        LogWarningCiudadNoEncontradaConDetalles(codigoCiudad, provinciaIdAffinity, ciudadesEncontradas);
        return null;
    }

    /// <summary>
    /// Registra warning cuando no se encontró la ciudad
    /// </summary>
    private void LogWarningCiudadNoEncontrada(string codigoCiudad, int provinciaIdAffinity)
    {
        _loggerEventGrid.Warning(
            $"No se encontró ciudad '{codigoCiudad}' en el catálogo de Affinity para provincia {provinciaIdAffinity}",
            new Dictionary<string, string>
            {
                { CodigoCiudad, codigoCiudad },
                { ProvinciaIdAffinity, provinciaIdAffinity.ToString() }
            });
    }

    /// <summary>
    /// Registra warning cuando no se encontró la ciudad con detalles
    /// </summary>
    private void LogWarningCiudadNoEncontradaConDetalles(string codigoCiudad, int provinciaIdAffinity, List<string> ciudadesEncontradas)
    {
        _loggerEventGrid.Warning(
            $"No se encontró ciudad '{codigoCiudad}' en el catálogo de Affinity para provincia {provinciaIdAffinity}",
            new Dictionary<string, string>
            {
                { CodigoCiudad, codigoCiudad },
                { ProvinciaIdAffinity, provinciaIdAffinity.ToString() },
                { "CiudadesDisponibles", ciudadesEncontradas != null && ciudadesEncontradas.Count > 0 
                    ? string.Join("; ", ciudadesEncontradas.Take(10)) 
                    : string.Empty },
                { ClavesLogging.TotalCiudades, (ciudadesEncontradas?.Count ?? 0).ToString() }
            });
    }

    /// <summary>
    /// Registra error al convertir código de ciudad
    /// </summary>
    private void LogErrorConvertirCodigoCiudad(string codigoCiudad, int provinciaIdAffinity, Exception ex)
    {
        _loggerEventGrid.Error(
            MensajesLogging.ErrorConvertirCodigoCiudad,
            ex,
            new Dictionary<string, string>
            {
                { CodigoCiudad, codigoCiudad },
                { ProvinciaIdAffinity, provinciaIdAffinity.ToString() }
            });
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
                        { ClavesLogging.CodigoGenero, codigoGenero },
                        { ClavesLogging.Exito, respuesta.Exito.ToString() },
                        { ClavesLogging.DatosEsNull, (respuesta.Datos == null).ToString() },
                        { ClavesLogging.CantidadDatos, respuesta.Datos?.Count.ToString() ?? "0" }
                    });
                return null;
            }

            var codigoNormalizado = codigoGenero.Trim().ToUpperInvariant();

            _loggerEventGrid.Info(
                $"Iniciando búsqueda de género en catálogo: código recibido = '{codigoGenero}', normalizado = '{codigoNormalizado}', total géneros = {respuesta.Datos.Count}",
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoGenero, codigoGenero },
                    { ClavesLogging.CodigoNormalizado, codigoNormalizado },
                    { ClavesLogging.TotalGeneros, respuesta.Datos.Count.ToString() }
                });

            // Iterar sobre la lista de géneros
            // El campo 'id' que viene del catálogo ES el IdAffinity que necesitamos
            // Nota: El JSON puede venir con 'id' como long o double, pero Affinity espera int en los requests
            var resultado = BuscarGeneroEnLista(respuesta.Datos, codigoNormalizado, codigoGenero);
            if (resultado.HasValue)
            {
                return resultado.Value;
            }

            LogWarningGeneroNoEncontrado(codigoGenero, codigoNormalizado, respuesta.Datos.Count);
            return null;
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            _loggerEventGrid.Warning(
                MensajesLogging.ServicioCatalogosNoDisponibleGrpc,
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoGenero, codigoGenero },
                    { StatusCode, rpcEx.StatusCode.ToString() },
                    { StatusDetail, rpcEx.Status.Detail ?? string.Empty }
                });
            return null;
        }
        catch (Exception ex)
        {
            LogErrorConvertirCodigoGenero(codigoGenero, ex);
            return null;
        }
    }

    /// <summary>
    /// Busca un género en la lista de géneros del catálogo
    /// </summary>
    private int? BuscarGeneroEnLista(
        List<AffinityDtos.GeneroDto> generos,
        string codigoNormalizado,
        string codigoGenero)
    {
        foreach (var genero in generos)
        {
            var idAffinity = ConvertirIdGeneroLongAInt(genero.Id, codigoGenero);
            if (!idAffinity.HasValue)
            {
                continue;
            }

            var resultadoPorCodigo = BuscarGeneroPorCodigo(genero.Code, codigoNormalizado, codigoGenero, idAffinity.Value);
            if (resultadoPorCodigo.HasValue)
            {
                return resultadoPorCodigo.Value;
            }

            var resultadoPorNombre = BuscarGeneroPorNombre(genero.Name, codigoNormalizado, codigoGenero, idAffinity.Value);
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
    private int? ConvertirIdGeneroLongAInt(long idGeneroLong, string codigoGenero)
    {
        if (idGeneroLong > int.MaxValue || idGeneroLong < int.MinValue)
        {
            _loggerEventGrid.Warning(
                $"IdAffinity fuera del rango de int: {idGeneroLong}",
                new Dictionary<string, string>
                {
                    { ClavesLogging.CodigoGenero, codigoGenero },
                    { ClavesLogging.IdAffinityLong, idGeneroLong.ToString() }
                });
            return null;
        }
        return (int)idGeneroLong;
    }

    /// <summary>
    /// Busca un género por código
    /// </summary>
    private int? BuscarGeneroPorCodigo(string? codeValue, string codigoNormalizado, string codigoGenero, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(codeValue))
        {
            return null;
        }

        var codeNormalizadoEncontrado = codeValue.Trim().ToUpperInvariant();
        if (codeNormalizadoEncontrado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            LogGeneroEncontradoPorCodigo(codigoGenero, idAffinity, codeValue);
            return idAffinity;
        }

        return null;
    }

    /// <summary>
    /// Busca un género por nombre
    /// </summary>
    private int? BuscarGeneroPorNombre(string? nameValue, string codigoNormalizado, string codigoGenero, int idAffinity)
    {
        if (string.IsNullOrWhiteSpace(nameValue))
        {
            return null;
        }

        var nameNormalizado = nameValue.Trim().ToUpperInvariant();
        if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
        {
            LogGeneroEncontradoPorNombre(codigoGenero, idAffinity, nameValue);
            return idAffinity;
        }

        return null;
    }

    /// <summary>
    /// Registra cuando se encuentra un género por código
    /// </summary>
    private void LogGeneroEncontradoPorCodigo(string codigoGenero, int idAffinity, string codeValue)
    {
        _loggerEventGrid.Info(
            $"Género encontrado por código: '{codigoGenero}' -> IdAffinity: {idAffinity}",
            new Dictionary<string, string>
            {
                { ClavesLogging.CodigoGenero, codigoGenero },
                { IdAffinity, idAffinity.ToString() },
                { "CodeEncontrado", codeValue }
            });
    }

    /// <summary>
    /// Registra cuando se encuentra un género por nombre
    /// </summary>
    private void LogGeneroEncontradoPorNombre(string codigoGenero, int idAffinity, string nameValue)
    {
        _loggerEventGrid.Info(
            $"Género encontrado por nombre: '{codigoGenero}' -> IdAffinity: {idAffinity}",
            new Dictionary<string, string>
            {
                { ClavesLogging.CodigoGenero, codigoGenero },
                { IdAffinity, idAffinity.ToString() },
                { ClavesLogging.NameEncontrado, nameValue }
            });
    }

    /// <summary>
    /// Registra warning cuando no se encontró el género
    /// </summary>
    private void LogWarningGeneroNoEncontrado(string codigoGenero, string codigoNormalizado, int totalGeneros)
    {
        _loggerEventGrid.Warning(
            $"No se encontró género con código/nombre '{codigoGenero}' en el catálogo",
            new Dictionary<string, string>
            {
                { ClavesLogging.CodigoGenero, codigoGenero },
                { ClavesLogging.CodigoNormalizado, codigoNormalizado },
                { ClavesLogging.TotalGeneros, totalGeneros.ToString() }
            });
    }

    /// <summary>
    /// Registra error al convertir código de género
    /// </summary>
    private void LogErrorConvertirCodigoGenero(string codigoGenero, Exception ex)
    {
        _loggerEventGrid.Error(
            "Error al convertir código de género a ID de Affinity",
            ex,
            new Dictionary<string, string> { { ClavesLogging.CodigoGenero, codigoGenero } });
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
        // LIMITACIÓN CONOCIDA: No hay método gRPC disponible para obtener usuario por ID con IdAffinity.
        // El servicio de usuarios no expone este método actualmente. Se retorna null y se usará un valor por defecto (227).
        // Para resolver: Requiere actualización del proto de usuarios para incluir IdAffinity en la respuesta.
        _loggerEventGrid.Warning(
            "No se puede obtener IdAffinity del vendedor, se usará valor por defecto",
            new Dictionary<string, string> { { IdVendedor, idVendedor.ToString() } });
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
            var contactoConEmail = contactos
                .FirstOrDefault(c => c.Activo && !string.IsNullOrWhiteSpace(c.Correo));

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
                new Dictionary<string, string> { { IdClientes, idClientes.ToString() } });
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
            return CodigosProvincia.Pic; // Valor por defecto: código de Pichincha (id: 19 en Affinity, code: "PIC")
        }

        var codigoNormalizado = idCatProvincia.Trim().ToUpperInvariant();

        // Si es "NO_APLICA", usar valor por defecto
        if (codigoNormalizado == NoAplica)
        {
            return CodigosProvincia.Pic; // Valor por defecto: código de Pichincha (id: 19, code: "PIC")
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
    /// Convierte GUIDs, códigos de una letra (M/F) o valores vacíos a códigos válidos para Affinity
    /// </summary>
    private static string NormalizarCodigoGenero(string? idCatGenero)
    {
        if (string.IsNullOrWhiteSpace(idCatGenero))
        {
            return ValoresGenero.Masculino; // Valor por defecto
        }

        var codigoNormalizado = idCatGenero.Trim().ToUpperInvariant();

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

        // Si es un GUID, no podemos convertirlo directamente sin consultar el catálogo interno
        // Por ahora, usar valor por defecto y registrar un warning
        if (Guid.TryParse(codigoNormalizado, out _))
        {
            // Es un GUID, usar valor por defecto
            // LIMITACIÓN CONOCIDA: No hay método disponible para convertir GUID a código de Affinity.
            // Actualmente no hay un método disponible para esta conversión, por lo que se usa "MASCULINO" como valor por defecto.
            // Para resolver: Requiere implementación de método de conversión GUID -> código Affinity en el servicio de catálogos.
            return ValoresGenero.Masculino; // Valor por defecto cuando viene como GUID
        }

        // Si no coincide con ningún patrón conocido, usar valor por defecto
        return ValoresGenero.Masculino;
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
                _loggerEventGrid.Warning(
                    "No se pudo obtener tipos de cuenta desde el catálogo de Affinity",
                    new Dictionary<string, string>
                    {
                        { ClavesLogging.CodigoTipoCuenta, codigoTipoCuenta },
                        { ClavesLogging.Exito, respuesta.Exito.ToString() },
                        { ClavesLogging.DatosEsNull, (respuesta.Datos == null).ToString() },
                        { ClavesLogging.CantidadDatos, respuesta.Datos?.Count.ToString() ?? "0" }
                    });
                return null;
            }

            var codigoNormalizado = codigoTipoCuenta.Trim().ToUpperInvariant();

            _loggerEventGrid.Info(
                $"Iniciando búsqueda de tipo de cuenta en catálogo: código recibido = '{codigoTipoCuenta}', normalizado = '{codigoNormalizado}', total tipos = {respuesta.Datos.Count}",
                new Dictionary<string, string>
                {
                            { ClavesLogging.CodigoTipoCuenta, codigoTipoCuenta },
                    { ClavesLogging.CodigoNormalizado, codigoNormalizado },
                    { "TotalTiposCuenta", respuesta.Datos.Count.ToString() }
                });

            // Iterar sobre la lista de tipos de cuenta
            // El campo que debe usarse para Affinity es account_type_category_id (no account_type_id)
            foreach (var tipoCuenta in respuesta.Datos)
            {
                var accountTypeCode = tipoCuenta.AccountTypeCode;
                var accountTypeName = tipoCuenta.AccountTypeName;
                var accountTypeCategoryIdLong = tipoCuenta.AccountTypeCategoryId; // Este es el ID que debe usarse para Affinity
                var accountTypeIdLong = tipoCuenta.AccountTypeId; // Este NO se usa, solo para referencia

                // Convertir long a int (los IDs de Affinity normalmente caben en int)
                if (accountTypeCategoryIdLong > int.MaxValue || accountTypeCategoryIdLong < int.MinValue)
                {
                    _loggerEventGrid.Warning(
                        $"AccountTypeCategoryId fuera del rango de int: {accountTypeCategoryIdLong}",
                        new Dictionary<string, string>
                        {
                            { ClavesLogging.CodigoTipoCuenta, codigoTipoCuenta },
                            { "AccountTypeCategoryIdLong", accountTypeCategoryIdLong.ToString() }
                        });
                    continue;
                }

                var accountTypeCategoryId = (int)accountTypeCategoryIdLong;

                // Buscar por código (account_type_code) - comparación directa
                if (!string.IsNullOrWhiteSpace(accountTypeCode))
                {
                    var codeNormalizadoEncontrado = accountTypeCode.Trim().ToUpperInvariant();
                    if (codeNormalizadoEncontrado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
                    {
                        _loggerEventGrid.Info(
                            $"Tipo de cuenta encontrado por código: '{codigoTipoCuenta}' -> AccountTypeCategoryId: {accountTypeCategoryId}",
                            new Dictionary<string, string>
                            {
                                { ClavesLogging.CodigoTipoCuenta, codigoTipoCuenta },
                                { "AccountTypeCategoryId", accountTypeCategoryId.ToString() },
                                { "AccountTypeCode", accountTypeCode },
                                { "AccountTypeId", accountTypeIdLong.ToString() }
                            });
                        return accountTypeCategoryId; // Retornar account_type_category_id
                    }
                }

                // Buscar por nombre (account_type_name) si no se encontró por código
                if (!string.IsNullOrWhiteSpace(accountTypeName))
                {
                    var nameNormalizado = accountTypeName.Trim().ToUpperInvariant();
                    if (nameNormalizado.Equals(codigoNormalizado, StringComparison.OrdinalIgnoreCase))
                    {
                        _loggerEventGrid.Info(
                            $"Tipo de cuenta encontrado por nombre: '{codigoTipoCuenta}' -> AccountTypeCategoryId: {accountTypeCategoryId}",
                            new Dictionary<string, string>
                            {
                                { ClavesLogging.CodigoTipoCuenta, codigoTipoCuenta },
                                { "AccountTypeCategoryId", accountTypeCategoryId.ToString() },
                                { "AccountTypeName", accountTypeName },
                                { "AccountTypeId", accountTypeIdLong.ToString() }
                            });
                        return accountTypeCategoryId; // Retornar account_type_category_id
                    }
                }

                // También buscar por account_type_id como string (por si viene como "13")
                if (codigoNormalizado == accountTypeIdLong.ToString())
                {
                    _loggerEventGrid.Info(
                        $"Tipo de cuenta encontrado por account_type_id: '{codigoTipoCuenta}' -> AccountTypeCategoryId: {accountTypeCategoryId}",
                        new Dictionary<string, string>
                        {
                            { ClavesLogging.CodigoTipoCuenta, codigoTipoCuenta },
                            { "AccountTypeCategoryId", accountTypeCategoryId.ToString() },
                            { "AccountTypeId", accountTypeIdLong.ToString() }
                        });
                    return accountTypeCategoryId; // Retornar account_type_category_id
                }
            }

            _loggerEventGrid.Warning(
                $"No se encontró tipo de cuenta con código/nombre '{codigoTipoCuenta}' en el catálogo",
                new Dictionary<string, string>
                {
                            { ClavesLogging.CodigoTipoCuenta, codigoTipoCuenta },
                    { ClavesLogging.CodigoNormalizado, codigoNormalizado },
                    { "TotalTiposCuenta", respuesta.Datos.Count.ToString() }
                });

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
                    new Dictionary<string, string> { { CodigoTipoIdentificacion, codigoTipoIdentificacion ?? string.Empty } });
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
                new Dictionary<string, string> { { CodigoTipoIdentificacion, codigoTipoIdentificacion ?? string.Empty } });
            
            return null;
        }
        catch (RpcException rpcEx) when (rpcEx.StatusCode == Grpc.Core.StatusCode.Unavailable || rpcEx.StatusCode == Grpc.Core.StatusCode.DeadlineExceeded)
        {
            _loggerEventGrid.Warning(
                MensajesLogging.ServicioCatalogosNoDisponibleGrpc,
                new Dictionary<string, string>
                {
                    { CodigoTipoIdentificacion, codigoTipoIdentificacion ?? string.Empty },
                    { StatusCode, rpcEx.StatusCode.ToString() },
                    { StatusDetail, rpcEx.Status.Detail ?? string.Empty }
                });
            return null;
        }
        catch (JsonException jsonEx)
        {
            _loggerEventGrid.Error(
                MensajesLogging.ErrorDeserializarJsonTiposIdentificacion,
                jsonEx,
                new Dictionary<string, string> { { CodigoTipoIdentificacion, codigoTipoIdentificacion ?? string.Empty } });
            return null;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                MensajesLogging.ErrorObtenerCodigoIdentificacion,
                ex,
                new Dictionary<string, string> { { CodigoTipoIdentificacion, codigoTipoIdentificacion ?? string.Empty } });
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
            
            var datosUbicacion = new DatosUbicacionAffinity(provinciaIdAffinity, ciudadIdAffinity);
            var datosContacto = new DatosContactoAffinity(telefono, tipoTelefonoAcronimo, email);
            var datosMetodoPago = new DatosMetodoPagoAffinity(tipoCuentaIdAffinity, numeroCuenta);
            var datosVendedorZona = new DatosVendedorZonaAffinity(vendedorIdAffinity, zonificacionIdAffinity);
            
            var registrarPersonaRequest = ConstruirRequestRegistrarPersona(
                datosTitular, generoIdAffinity, datosUbicacion, datosVendedorZona,
                intervinienteTitular, datosContacto, venta.IdPlan, datosMetodoPago);
            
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
                    { IdCatProvinciaOriginal, codigoProvinciaOriginal ?? ValoresAdicionales.Null },
                    { CodigoProvinciaNormalizado, codigoProvincia }
                });
        }

        var codigoCiudadOriginal = intervinienteTitular.IdCatCiudad;
        var codigoCiudad = codigoCiudadOriginal ?? string.Empty;
        
        if (codigoProvincia == CodigosProvincia.Pic && 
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
                    { IdCatCiudadOriginal, codigoCiudadOriginal ?? ValoresAdicionales.Null },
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
                    { IdCatGeneroOriginal, codigoGeneroOriginal ?? ValoresAdicionales.Null },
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
        var provinciaIdNullable = await ConvertirCodigoProvinciaAIdAffinityAsync(codigoProvincia, cancellationToken);
        if (!provinciaIdNullable.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo convertir el código de provincia '{codigoProvincia}' a ID de Affinity. " +
                $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.");
        }

        int provinciaId = provinciaIdNullable.Value;

        var ciudadIdNullable = await ConvertirCodigoCiudadAIdAffinityAsync(codigoCiudad, provinciaId, cancellationToken);
        if (!ciudadIdNullable.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo convertir el código de ciudad '{codigoCiudad}' a ID de Affinity. " +
                $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.");
        }

        int ciudadId = ciudadIdNullable.Value;

        var generoIdNullable = await ConvertirCodigoGeneroAIdAffinityAsync(codigoGenero, cancellationToken);
        if (!generoIdNullable.HasValue)
        {
            throw new InvalidOperationException(
                $"No se pudo convertir el código de género '{codigoGenero}' a ID de Affinity. " +
                $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.");
        }

        int generoId = generoIdNullable.Value;

        return (provinciaId, ciudadId, generoId);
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
                    { IdVendedor, venta.IdVendedor.ToString() },
                    { VendedorIdAffinityFallback, ValoresAdicionales.VendedorIdAffinityFallback.ToString() }
                });
            vendedorId = ValoresAdicionales.VendedorIdAffinityFallback;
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
                    { IdClienteTipoTitular, venta.IdClienteTipoTitular.ToString() },
                    { "EmailFallback", ValoresAdicionales.EmailFallback }
                });
            email = ValoresAdicionales.EmailFallback;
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
    /// Datos de ubicación para Affinity
    /// </summary>
    private record DatosUbicacionAffinity(int ProvinciaId, int CiudadId);

    /// <summary>
    /// Datos de contacto para Affinity
    /// </summary>
    private record DatosContactoAffinity(string Telefono, string TipoTelefonoAcronimo, string Email);

    /// <summary>
    /// Datos de método de pago para Affinity
    /// </summary>
    private record DatosMetodoPagoAffinity(int TipoCuentaId, string NumeroCuenta);

    /// <summary>
    /// Datos de vendedor y zona para Affinity
    /// </summary>
    private record DatosVendedorZonaAffinity(int VendedorId, int? ZonificacionId);

    /// <summary>
    /// Construye el request para registrar persona en Affinity
    /// </summary>
    private static object ConstruirRequestRegistrarPersona(
        DatosCliente datosTitular,
        int generoId,
        DatosUbicacionAffinity datosUbicacion,
        DatosVendedorZonaAffinity datosVendedorZona,
        Interviniente intervinienteTitular,
        DatosContactoAffinity datosContacto,
        int idPlan,
        DatosMetodoPagoAffinity datosMetodoPago)
    {
        return new
        {
            codigoIdentificacion = datosTitular.TipoIdentificacion ?? "CED",
            identificacion = datosTitular.NumeroIdentificacion ?? string.Empty,
            nombre = datosTitular.Nombres ?? string.Empty,
            apellido = datosTitular.Apellidos ?? string.Empty,
            generoId = generoId,
            fechaNacimiento = datosTitular.FechaNacimiento!.Value.ToString("yyyy-MM-ddTHH:mm:ssZ"),
            provinciaId = datosUbicacion.ProvinciaId,
            vendedorId = datosVendedorZona.VendedorId,
            zonificacionId = datosVendedorZona.ZonificacionId,
            ciudadId = datosUbicacion.CiudadId,
            direccion = intervinienteTitular.Direccion,
            telefono = datosContacto.Telefono,
            tipoTelefonoAcronimo = datosContacto.TipoTelefonoAcronimo,
            email = datosContacto.Email,
            detallePlanId = idPlan,
            tipoCuentaId = datosMetodoPago.TipoCuentaId,
            numeroCuenta = datosMetodoPago.NumeroCuenta,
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
        var content = new StringContent(jsonBody, Encoding.UTF8, ApplicationJson);
        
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
        MetodoPagoCliente? metodoPagoActivo,
        CancellationToken cancellationToken)
    {
        try
        {
            var catalogosBaseUrl = _configuration[CatalogosApiBaseUrl];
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

            // Obtener inmuebles de la venta (los datos de dirección vienen de aquí)
            var inmuebles = await _repositorios.InmuebleRepositorio.ObtenerTodosPorIdVentasAsync(
                venta.IdVentas, cancellationToken);
            
            if (inmuebles == null || inmuebles.Count == 0)
            {
                throw new InvalidOperationException(
                    $"No se puede registrar propiedad: no se encontraron inmuebles para la venta {venta.IdVentas}. " +
                    $"Los datos de dirección del bien deben venir de la tabla Ventas.Inmuebles.");
            }

            // Usar el primer inmueble activo (generalmente hay uno por venta)
            var inmueble = inmuebles.FirstOrDefault(i => i.Activo) ?? inmuebles[0];
            
            _loggerEventGrid.Info(
                "Inmueble encontrado para registrar propiedad",
                new Dictionary<string, string>
                {
                    { IdVentas, venta.IdVentas.ToString() },
                    { "IdInmuebles", inmueble.IdInmuebles.ToString() },
                    { "IdCatProvincia", inmueble.IdCatProvincia },
                    { "IdCatCiudad", inmueble.IdCatCiudad },
                    { CallePrincipal, inmueble.CallePrincipal },
                    { Sector, inmueble.Sector }
                });

            // Normalizar código de provincia desde el inmueble (no del interviniente)
            // La BD puede tener: "NO_APLICA", valores vacíos, códigos como "PICH", o GUIDs
            var codigoProvinciaOriginal = inmueble.IdCatProvincia;
            var codigoProvincia = NormalizarCodigoProvincia(codigoProvinciaOriginal);
            
            // Registrar warning si se usó valor por defecto
            if (string.IsNullOrWhiteSpace(codigoProvinciaOriginal) || 
                codigoProvinciaOriginal.Equals(NoAplica, StringComparison.OrdinalIgnoreCase))
            {
                _loggerEventGrid.Warning(
                    $"Provincia del interviniente normalizada: '{codigoProvinciaOriginal}' -> '{codigoProvincia}'",
                    new Dictionary<string, string>
                    {
                        { IdVentas, venta.IdVentas.ToString() },
                        { IdIntervinienteTitular, intervinienteTitular.IdIntervinientes.ToString() },
                        { IdCatProvinciaOriginal, codigoProvinciaOriginal ?? ValoresAdicionales.Null },
                        { CodigoProvinciaNormalizado, codigoProvincia }
                    });
            }

            // Normalizar código de ciudad si la provincia es Pichincha (PIC)
            var codigoCiudadOriginal = intervinienteTitular.IdCatCiudad;
            var codigoCiudad = codigoCiudadOriginal;
            
            // Si la provincia es Pichincha (PIC) y la ciudad está vacía o es "NO_APLICA", usar QUITO por defecto
            if (codigoProvincia == CodigosProvincia.Pic && 
                (string.IsNullOrWhiteSpace(codigoCiudadOriginal) || 
                codigoCiudadOriginal.Equals(NoAplica, StringComparison.OrdinalIgnoreCase)))
            {
                codigoCiudad = "QUITO"; // Valor por defecto cuando provincia es Pichincha
                _loggerEventGrid.Warning(
                    $"Ciudad del interviniente normalizada: '{codigoCiudadOriginal}' -> '{codigoCiudad}' (provincia: {codigoProvincia})",
                    new Dictionary<string, string>
                    {
                        { IdVentas, venta.IdVentas.ToString() },
                        { IdIntervinienteTitular, intervinienteTitular.IdIntervinientes.ToString() },
                        { IdCatCiudadOriginal, codigoCiudadOriginal ?? ValoresAdicionales.Null },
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
                    { CodigoProvinciaOriginal, codigoProvinciaOriginal ?? ValoresAdicionales.Null },
                    { CodigoProvinciaNormalizado, codigoProvincia }
                });
            
            var provinciaIdAffinityNullable = await ConvertirCodigoProvinciaAIdAffinityAsync(
                codigoProvincia, cancellationToken);
            
            if (!provinciaIdAffinityNullable.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo convertir el código de provincia '{codigoProvincia}' a ID de Affinity. " +
                    $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo. " +
                    $"Verifique que el servicio 'saludsa-catalogos-api' esté ejecutándose y accesible.");
            }

            int provinciaIdAffinity = provinciaIdAffinityNullable.Value;

            var ciudadIdAffinityNullable = await ConvertirCodigoCiudadAIdAffinityAsync(
                codigoCiudad, provinciaIdAffinity, cancellationToken);
            
            if (!ciudadIdAffinityNullable.HasValue)
            {
                throw new InvalidOperationException(
                    $"No se pudo convertir el código de ciudad '{codigoCiudad}' a ID de Affinity. " +
                    $"El servicio de catálogos puede no estar disponible o el código no existe en el catálogo.");
            }

            int ciudadIdAffinity = ciudadIdAffinityNullable.Value;

            var vendedorIdAffinityNullable = await ObtenerIdAffinityVendedorAsync(venta.IdVendedor, cancellationToken);
            int vendedorIdAffinity;
            if (!vendedorIdAffinityNullable.HasValue)
            {
                _loggerEventGrid.Warning(
                    "No se pudo obtener el IdAffinity del vendedor, usando valor hardcodeado como fallback",
                    new Dictionary<string, string>
                    {
                        { IdVendedor, venta.IdVendedor.ToString() },
                        { VendedorIdAffinityFallback, ValoresAdicionales.VendedorIdAffinityFallback.ToString() }
                    });
                vendedorIdAffinity = ValoresAdicionales.VendedorIdAffinityFallback;
            }
            else
            {
                vendedorIdAffinity = vendedorIdAffinityNullable.Value;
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
                        { IdClienteTipoTitular, venta.IdClienteTipoTitular.ToString() },
                        { "EmailFallback", ValoresAdicionales.EmailFallback }
                    });
                email = ValoresAdicionales.EmailFallback; // Valor hardcodeado por defecto para probar el flujo
            }

            // Construir dirección desde los campos del inmueble
            var direccion = ConstruirDireccionDesdeInmueble(inmueble);
            
            _loggerEventGrid.Info(
                "Dirección construida desde inmueble",
                new Dictionary<string, string>
                {
                    { IdVentas, venta.IdVentas.ToString() },
                    { "IdInmuebles", inmueble.IdInmuebles.ToString() },
                    { "Direccion", direccion },
                    { CallePrincipal, inmueble.CallePrincipal ?? ValoresAdicionales.Null },
                    { Sector, inmueble.Sector ?? ValoresAdicionales.Null },
                    { NumeroCasa, inmueble.NumeroCasa ?? ValoresAdicionales.Null }
                });

            // Extraer datos del método de pago
            var (_, tipoCuenta, numeroCuenta) = ExtraerDatosMetodoPago(metodoPagoActivo);
            
            _loggerEventGrid.Info(
                "Datos del método de pago extraídos",
                new Dictionary<string, string>
                {
                    { IdVentas, venta.IdVentas.ToString() },
                    { ClavesJson.TipoCuenta, tipoCuenta ?? ValoresAdicionales.Null },
                    { ClavesJson.NumeroCuenta, numeroCuenta ?? ValoresAdicionales.Null },
                    { "MetodoPagoActivo", metodoPagoActivo != null ? "true" : "false" }
                });
            
            if (string.IsNullOrWhiteSpace(numeroCuenta))
            {
                // Hardcodeado: usar número de cuenta por defecto si no hay método de pago
                numeroCuenta = ValoresAdicionales.NumeroCuentaFallback;
                _loggerEventGrid.Warning(
                    "No se encontró número de cuenta en método de pago, usando valor hardcodeado",
                    new Dictionary<string, string>
                    {
                        { IdVentas, venta.IdVentas.ToString() },
                        { "NumeroCuentaFallback", ValoresAdicionales.NumeroCuentaFallback }
                    });
            }

            var tipoCuentaIdAffinityNullable = await ConvertirCodigoTipoCuentaAIdAffinityAsync(tipoCuenta, cancellationToken);
            int tipoCuentaIdAffinity;
            if (!tipoCuentaIdAffinityNullable.HasValue)
            {
                // Hardcodeado: usar tipo de cuenta por defecto si no se puede convertir
                tipoCuentaIdAffinity = ValoresAdicionales.TipoCuentaIdAffinityFallback;
                _loggerEventGrid.Warning(
                    $"No se pudo convertir el código de tipo de cuenta '{tipoCuenta}' a ID de Affinity, usando valor hardcodeado",
                    new Dictionary<string, string>
                    {
                        { IdVentas, venta.IdVentas.ToString() },
                        { ClavesJson.TipoCuenta, tipoCuenta ?? ValoresAdicionales.Null },
                        { "TipoCuentaIdAffinityFallback", ValoresAdicionales.TipoCuentaIdAffinityFallback.ToString() }
                    });
            }
            else
            {
                tipoCuentaIdAffinity = tipoCuentaIdAffinityNullable.Value;
            }

            // Obtener código de identificación desde catálogo de Affinity
            var codigoIdentificacion = ValoresAdicionales.Cedula; // Hardcodeado: código por defecto
            
            if (!string.IsNullOrWhiteSpace(datosTitular.TipoIdentificacion))
            {
                var codigoIdentificacionObtenido = await ObtenerCodigoIdentificacionDesdeCatalogoAsync(
                    datosTitular.TipoIdentificacion, cancellationToken);
                
                if (!string.IsNullOrWhiteSpace(codigoIdentificacionObtenido))
                {
                    codigoIdentificacion = codigoIdentificacionObtenido;
                }
                else
                {
                    _loggerEventGrid.Warning(
                        $"No se pudo obtener el código de identificación de Affinity para el tipo '{datosTitular.TipoIdentificacion}', usando valor hardcodeado",
                        new Dictionary<string, string>
                        {
                            { IdVentas, venta.IdVentas.ToString() },
                            { "TipoIdentificacion", datosTitular.TipoIdentificacion },
                            { "CodigoIdentificacionFallback", codigoIdentificacion }
                        });
                }
            }
            else
            {
                _loggerEventGrid.Warning(
                    "No se proporcionó tipo de identificación, usando código hardcodeado",
                    new Dictionary<string, string>
                    {
                        { IdVentas, venta.IdVentas.ToString() },
                        { "CodigoIdentificacionFallback", codigoIdentificacion }
                    });
            }

            // Determinar coberturas basándose en el tipo de bien del inmueble
            // Si tiene DetalleEstructura, probablemente tiene cobertura de estructura
            var tieneCoberturaEstructura = !string.IsNullOrWhiteSpace(inmueble.DetalleEstructura) || 
                                          inmueble.IdCatTipoBien?.Contains("ESTRUCTURA", StringComparison.OrdinalIgnoreCase) == true ||
                                          inmueble.IdCatTipoBien?.Contains("EDIFICACION", StringComparison.OrdinalIgnoreCase) == true;
            
            // Por defecto, los bienes tienen cobertura de contenido
            var tieneCoberturaContenido = true;
            
            // EstructuraId: usar 1 por defecto si tiene cobertura de estructura, null si no
            var estructuraId = tieneCoberturaEstructura ? (int?)1 : null;
            
            // NombreNegocio: usar RazónSocial del interviniente si es jurídico, null si es natural
            var nombreNegocio = !string.IsNullOrWhiteSpace(intervinienteTitular.RazonSocial) 
                ? intervinienteTitular.RazonSocial 
                : null;

            _loggerEventGrid.Info(
                "Construyendo request para registrar propiedad en Affinity",
                new Dictionary<string, string>
                {
                    { IdVentas, venta.IdVentas.ToString() },
                    { "IdInmuebles", inmueble.IdInmuebles.ToString() },
                    { "IdCatTipoBien", inmueble.IdCatTipoBien ?? string.Empty },
                    { "TieneCoberturaContenido", tieneCoberturaContenido.ToString() },
                    { "TieneCoberturaEstructura", tieneCoberturaEstructura.ToString() },
                    { EstructuraId, estructuraId?.ToString() ?? ValoresAdicionales.Null },
                    { NombreNegocio, nombreNegocio ?? ValoresAdicionales.Null }
                });

            // Construir el request para registrar propiedad/bienes
            var registrarPropiedadRequest = new
            {
                codigoIdentificacion = codigoIdentificacion,
                identificacion = datosTitular.NumeroIdentificacion ?? string.Empty,
                nombre = datosTitular.Nombres ?? string.Empty,
                apellido = datosTitular.Apellidos ?? string.Empty,
                fechaNacimiento = datosTitular.FechaNacimiento?.ToString("yyyy-MM-ddTHH:mm:ssZ"),
                vendedorId = vendedorIdAffinity,
                detallePlanId = venta.IdPlan,
                provinciaId = provinciaIdAffinity,
                ciudadId = ciudadIdAffinity,
                tipoCuentaId = tipoCuentaIdAffinity,
                tieneCoberturaContenido = tieneCoberturaContenido,
                tieneCoberturaEstructura = tieneCoberturaEstructura,
                estructuraId = estructuraId,
                nombreNegocio = nombreNegocio,
                direccion = direccion,
                email = email,
                cuentaOnlineId = (int?)null, // Hardcodeado: no disponible en el sistema actual
                anoConstruccion = inmueble.AnioConstruccion?.ToString(),
                numeroPisos = inmueble.NumeroPisos,
                telefono = telefono,
                tipoTelefonoId = tipoTelefonoId,
                callesPrincipales = !string.IsNullOrWhiteSpace(inmueble.CallePrincipal) ? inmueble.CallePrincipal : null,
                numeracion = !string.IsNullOrWhiteSpace(inmueble.NumeroCasa) ? inmueble.NumeroCasa : null,
                facturacion = (object?)null, // Hardcodeado: no se envía facturación por defecto
                sucursales = (object?)null // Hardcodeado: no se envían sucursales por defecto
            };

            var jsonBody = JsonSerializer.Serialize(registrarPropiedadRequest);
            var httpClient = _httpClientFactory.CreateClient();
            httpClient.BaseAddress = new Uri(catalogosBaseUrl);
            httpClient.Timeout = TimeSpan.FromSeconds(30);

            var content = new StringContent(jsonBody, Encoding.UTF8, ApplicationJson);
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
