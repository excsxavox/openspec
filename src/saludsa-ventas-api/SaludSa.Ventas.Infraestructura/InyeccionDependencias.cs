using System.Net.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Infraestructura;
using SaludSa.Compartido.Grpc.Perfil;
using SaludSa.Menu.Api.Grpc;
using SaludSa.Compartido.Infraestructura.Clientes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Servicios;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.Puertos;
using SaludSa.Ventas.Core.ZonificacionVenta.Dominio.Repositorios;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.GestionFichaCliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.DbContext;
using SaludSa.Ventas.Infraestructura.ManejadoresFichaCallCenter;
using SaludSa.Ventas.Infraestructura.Repositorios;
using SaludSa.Ventas.Infraestructura.Certificado.Ventas;
using SaludSa.Ventas.Infraestructura.Servicios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;
using SaludSa.Ventas.Infraestructura.Adaptadores;
using SaludSa.Ventas.Infraestructura.Clientes;
using SaludSa.Ventas.Infraestructura.Incentivos;
using SaludSa.Ventas.Infraestructura.Incentivos.ManejadoresTablaIncentivosPorAgencia;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Repositorios;
using SaludSa.Ventas.Nucleo.Venta.Dominio.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using Microsoft.EntityFrameworkCore;
using StackExchange.Redis;

namespace SaludSa.Ventas.Infraestructura;

public static class InyeccionDependencias
{
    private const string HeaderAccept = "Accept";
    private const string ContentTypeApplicationJson = "application/json";

    /// <summary>
    /// Normaliza una URL base asegurando que termine con '/' para que las rutas relativas funcionen correctamente
    /// </summary>
    private static Uri NormalizarBaseUri(string baseUrl)
    {
        if (string.IsNullOrWhiteSpace(baseUrl))
        {
            throw new ArgumentException("La URL base no puede ser nula o vacía", nameof(baseUrl));
        }

        // Asegurar que la URL termine con '/'
        var normalizedUrl = baseUrl.TrimEnd();
        if (!normalizedUrl.EndsWith('/'))
        {
            normalizedUrl += '/';
        }

        return new Uri(normalizedUrl, UriKind.Absolute);
    }

    /// <summary>
    /// Registra clientes gRPC de Reportes (descargas) y servicios asociados.
    /// </summary>
    private static void RegistrarClienteGrpcReportes(IServiceCollection services, IConfiguration configuration)
    {
        var reportesGrpcUrl = configuration["gRPC:ReportesUrl"];
        if (!string.IsNullOrWhiteSpace(reportesGrpcUrl))
        {
            services.AgregarClienteGrpcDescargas(configuration);
            services.AddScoped<SaludSa.Ventas.Core.Certificado.Dominio.Servicios.IGenerarNombreArchivoDescargasServicio, GenerarNombreArchivoDescargasAdaptador>();
        }
        else
        {
            services.AddScoped<SaludSa.Ventas.Core.Certificado.Dominio.Servicios.IGenerarNombreArchivoDescargasServicio, GenerarNombreArchivoDescargasStub>();
        }
    }

    /// <summary>
    /// Registra el cliente HTTP de la API Affinity según <c>Affinity:BaseUrl</c>.
    /// </summary>
    private static void RegistrarHttpClientAffinityApi(IServiceCollection services, IConfiguration configuration)
    {
        var affinityBaseUrl = configuration["Affinity:BaseUrl"];
        if (!string.IsNullOrEmpty(affinityBaseUrl))
        {
            services.AddHttpClient<IAffinityApiCliente, AffinityApiCliente>(client =>
            {
                client.BaseAddress = NormalizarBaseUri(affinityBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(60);
                client.DefaultRequestHeaders.Add(HeaderAccept, ContentTypeApplicationJson);
            });
        }
        else
        {
            // En desarrollo, si Affinity no está configurado, registrar sin BaseAddress.
            // La aplicación inicia; los endpoints que usen Affinity fallarán en tiempo de ejecución.
            services.AddHttpClient<IAffinityApiCliente, AffinityApiCliente>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(60);
                client.DefaultRequestHeaders.Add(HeaderAccept, ContentTypeApplicationJson);
            });
        }
    }

    /// <summary>
    /// Registra servicios de la capa de Infraestructura
    /// </summary>
    public static IServiceCollection AgregarInfraestructuraVentas(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Cliente gRPC para consumir el microservicio de Catalogos (Redis/Affinity y BD)
        // Usa la configuración compartida: gRPC:CatalogosUrl (Key Vault: gRPC--CatalogosUrl)
        services.AgregarClienteGrpcCatalogos(configuration);

        // Cliente gRPC para consumir el microservicio de Seguridad (encriptación/desencriptación)
        // Usa la configuración compartida: gRPC:SeguridadUrl
        services.AgregarClienteGrpcSeguridad(configuration);

        // Cliente gRPC para consumir el microservicio de Usuarios (obtener IdAffinity desde CompaniaNegocio)
        // Usa la configuración compartida: gRPC:UsuariosUrl
        services.AgregarClienteGrpcUsuarios(configuration);

        // Cliente gRPC Perfil (nombre de perfil por usuario para reporte incentivos). Requiere gRPC:PerfilUrl configurado.
        if (string.IsNullOrWhiteSpace(configuration["gRPC:PerfilUrl"]))
            throw new InvalidOperationException("No está configurada la URL del servicio gRPC de Perfil. Configure gRPC:PerfilUrl.");
        services.AgregarClienteGrpcPerfil(configuration);

        // Cliente gRPC para consumir el microservicio de Blob Storage
        // Usa la configuración compartida: gRPC:BlobStorageUrl
        services.AgregarClienteGrpcBlobStorage(configuration);

        // Cliente gRPC para consumir el microservicio de Conexión Externa
        // Usa la configuración compartida: gRPC:ConexionExternaUrl
        services.AgregarClienteGrpcConexionExterna(configuration);

        // Cliente gRPC para descargas de Reportes (nombres de archivo y registro en DescargasReportes)
        RegistrarClienteGrpcReportes(services, configuration);

        // Cliente HTTP compartido para Affinity (arquitectura hexagonal)
        // Maneja automáticamente la autenticación y obtención del token
        services.AgregarAffinityCliente(configuration);

        // Registrar IVentasUnidadTrabajo para abstraer el acceso a DbContext en casos de uso
        // VentasDbContext ya está registrado en Program.cs, aquí solo registramos la interfaz
        services.AddScoped<IVentasUnidadTrabajo>(sp => sp.GetRequiredService<VentasDbContext>());

        // Cliente HTTP para consumir DIRECTAMENTE la API de Affinity
        // Usa las credenciales de Key Vault: Affinity:Username, Affinity:Password, Affinity:BaseUrl
        RegistrarHttpClientAffinityApi(services, configuration);

        // Cliente HTTP para consumir el microservicio de Catalogos (HTTP REST)
        // Usa la configuración: CatalogosApi:BaseUrl
        var catalogosBaseUrl = configuration["CatalogosApi:BaseUrl"];
        if (!string.IsNullOrEmpty(catalogosBaseUrl))
        {
            services.AddHttpClient("CatalogosApi", client =>
            {
                client.BaseAddress = NormalizarBaseUri(catalogosBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(180); // Timeout aumentado a 180 segundos (3 minutos) para consultas lentas cuando contratante ≠ titular
                client.DefaultRequestHeaders.Add(HeaderAccept, ContentTypeApplicationJson);
            });
        }

        // Cliente HTTP para consumir el microservicio de Usuarios
        // Usa la configuración: Usuarios:BaseUrl (puerto 5109 para HTTP REST)
        // NO usar gRPC:UsuariosUrl aquí porque es para gRPC (puerto 5012)
        var usuariosBaseUrl = configuration["Usuarios:BaseUrl"];
        
        if (!string.IsNullOrEmpty(usuariosBaseUrl))
        {
            services.AddHttpClient<IServicioUsuarios, ServicioUsuarios>(client =>
            {
                client.BaseAddress = NormalizarBaseUri(usuariosBaseUrl);
                client.Timeout = TimeSpan.FromSeconds(60); // Aumentado para evitar timeouts durante generación de certificados
                client.DefaultRequestHeaders.Add(HeaderAccept, ContentTypeApplicationJson);
            });
        }
        else
        {
            // En desarrollo, si Usuarios no está configurado, registrar sin BaseAddress
            services.AddHttpClient<IServicioUsuarios, ServicioUsuarios>(client =>
            {
                client.Timeout = TimeSpan.FromSeconds(60); // Aumentado para evitar timeouts durante generación de certificados
                client.DefaultRequestHeaders.Add(HeaderAccept, ContentTypeApplicationJson);
            });
        }

        services.AddHttpClient("ImagenesExternas", client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });

        // NOTA: Ya no se usa HTTP REST para Conexión Externa, ahora se usa gRPC
        // El cliente gRPC se configura arriba con AgregarClienteGrpcConexionExterna

        // Registrar servicios (Servicios -> Implementaciones)
        services.AddScoped<IServicioAffinityApi, ServicioAffinityApi>();
        services.AddScoped<IServicioCatalogos, ServicioCatalogos>();
        services.AddScoped<IServicioEstadoContratoResumido, ServicioEstadoContratoResumido>();
        services.AddScoped<IServicioConexionExterna, ServicioConexionExterna>();
        services.AddScoped<IServicioDependientes, ServicioDependientes>();
        services.AddScoped<IServicioIncidentesCustomerSupport, ServicioIncidentesCustomerSupport>();
        services.AddScoped<IServicioControlCalidadCustomerSupport, ServicioControlCalidadCustomerSupport>();
        services.AddScoped<IServicioCitasCustomerSupport, ServicioCitasCustomerSupport>();
        services.AddScoped<IServicioCustomerServiceCustomerSupport, ServicioCustomerServiceCustomerSupport>();
        services.AddScoped<IServicioServiciosAsistenciaPorClienteCompania, ServicioServiciosAsistenciaPorClienteCompania>();
        services.AddScoped<IServicioCrearSolicitudAsistenciaCustomerSupport, ServicioCrearSolicitudAsistenciaCustomerSupport>();
        services.AddScoped<IServicioWelcomeCampaignCustomerSupport, ServicioWelcomeCampaignCustomerSupport>();
        services.AddScoped<IDependenciasServiciosCustomerSupportFichaCliente, DependenciasServiciosCustomerSupportFichaCliente>(sp =>
            new DependenciasServiciosCustomerSupportFichaCliente(
                sp.GetRequiredService<IServicioIncidentesCustomerSupport>(),
                sp.GetRequiredService<IServicioControlCalidadCustomerSupport>(),
                sp.GetRequiredService<IServicioCitasCustomerSupport>(),
                sp.GetRequiredService<IServicioCustomerServiceCustomerSupport>(),
                sp.GetRequiredService<IServicioWelcomeCampaignCustomerSupport>()));
        services.AddScoped<IDependenciasFichaClienteCasosDeUso, DependenciasFichaClienteCasosDeUso>(sp =>
            new DependenciasFichaClienteCasosDeUso(
                sp.GetRequiredService<IConsultarActividadRecienteCasoDeUso>(),
                sp.GetRequiredService<IConsultarDatosClientePorSponsorCasoDeUso>(),
                sp.GetRequiredService<IConsultarProductosClienteCasoDeUso>(),
                sp.GetRequiredService<IConsultarInfoClienteCasoDeUso>(),
                sp.GetRequiredService<IConsultarClientesListadoCasoDeUso>(),
                sp.GetRequiredService<IConsultarPagosInstalmentosCasoDeUso>(),
                sp.GetRequiredService<IConsultarSponsorsPorClienteCasoDeUso>(),
                sp.GetRequiredService<IObtenerFichaVentaClienteCasoDeUso>(),
                sp.GetRequiredService<IObtenerDetalleVentaFichaClienteCasoDeUso>(),
                sp.GetRequiredService<IConsultarContrapartesFichaCasoDeUso>()));
        services.AddScoped<IExportarPagosFichaClientePdfCasoDeUso, ExportarPagosFichaClientePdfCasoDeUso>();
        services.AddScoped<IServicioPagosInstalmentos, ServicioPagosInstalmentos>();
        services.AddScoped<IObtenerNombreArchivoDigitalizacionServicio, ObtenerNombreArchivoDigitalizacionServicio>();
        services.AddScoped<IServicioUsuarios>(sp =>
            new ServicioUsuarios(
                sp.GetRequiredService<SaludSa.Compartido.Grpc.Clientes.IUsuariosGrpcClient>(),
                sp.GetRequiredService<SaludSa.Compartido.Grpc.Usuarios.UsuariosGrpc.UsuariosGrpcClient>(),
                sp.GetRequiredService<SaludSa.Compartido.Logging.Abstractions.ILoggerPort>()));
        services.AddScoped<IConsultaVentasConClienteServiciosExternos, ConsultaVentasConClienteServiciosExternos>();
        services.AddScoped<IServicioCompania>(sp =>
            new ServicioCompania(
                sp.GetRequiredService<SaludSa.Compartido.Grpc.Clientes.IUsuariosGrpcClient>(),
                sp.GetRequiredService<SaludSa.Compartido.Grpc.Clientes.IBlobStorageGrpcClient>(),
                sp.GetRequiredService<SaludSa.Compartido.Logging.Abstractions.ILoggerPort>()));
        services.AddScoped<IAprovisionarEstructuraBlobDigitalizacionCertificadoServicio, AprovisionarEstructuraBlobDigitalizacionCertificadoServicio>();
        services.AddScoped<IObtenerIdCompaniaUsuarioPort, ObtenerIdCompaniaUsuarioAdaptador>();
        services.AddScoped<IServicioImagenes, ServicioImagenes>();
        services.AddScoped<IResolverPrefijoRutaCertificadoBlobPuerto, ResolverPrefijoRutaCertificadoBlobServicio>();
        services.AddScoped<IServicioBlobStorage, ServicioBlobStorageViaGrpc>();
        services.AddScoped<ICatalogoCertificadosServicio, CertificadoAdaptador>();
        // Configuraciones Nueva Venta: Local (disco), Blob (contenedor fijo) o Blob vía base (ParametrizacionVentana en Menu)
        services.Configure<ConfiguracionNuevaVentaBlobOpciones>(
            configuration.GetSection(ConfiguracionNuevaVentaBlobOpciones.SectionName));
        var origenConfig = configuration["ConfiguracionNuevaVenta:Origen"] ?? "Local";
        var menuGrpcUrl = configuration["gRPC:MenuUrl"];
        var menuUrlConfigurada = !string.IsNullOrWhiteSpace(menuGrpcUrl);
        if (string.Equals(origenConfig, "Blob", StringComparison.OrdinalIgnoreCase) && !menuUrlConfigurada)
        {
            throw new InvalidOperationException("Cuando ConfiguracionNuevaVenta:Origen=Blob se requiere gRPC:MenuUrl.");
        }

        if (menuUrlConfigurada)
        {
            var menuUri = new Uri(menuGrpcUrl!);
            services.AddGrpcClient<MenuGrpc.MenuGrpcClient>(options =>
            {
                options.Address = menuUri;
            })
            .ConfigureChannel(channel =>
            {
                channel.HttpHandler = new SocketsHttpHandler
                {
                    EnableMultipleHttp2Connections = true,
                    KeepAlivePingDelay = TimeSpan.FromSeconds(60),
                    KeepAlivePingTimeout = TimeSpan.FromSeconds(30)
                };
            });
        }

        if (string.Equals(origenConfig, "Blob", StringComparison.OrdinalIgnoreCase))
        {
            services.AddHttpClient();
            services.AddScoped<ILectorContenidoConfiguracion, LectorContenidoConfiguracionDesdeBase>();
        }
        else
        {
            services.AddScoped<ILectorContenidoConfiguracion, LectorContenidoConfiguracionLocal>();
        }

        services.AddScoped<IProveedorContextoPerfilZonificacionVentaPort>(sp =>
            new ProveedorContextoPerfilZonificacionVentaAdaptador(
                sp.GetRequiredService<PerfilGrpc.PerfilGrpcClient>(),
                sp.GetService<MenuGrpc.MenuGrpcClient>(),
                sp.GetRequiredService<SaludSa.Compartido.Logging.Abstractions.ILoggerPort>()));

        services.AddScoped<IConfiguracionNuevaVentaServicio, ConfiguracionNuevaVentaServicio>();
        
        // Registrar dependencias agrupadas para servicios de infraestructura
        services.AddScoped<DependenciasRepositoriosVenta>(sp =>
            new DependenciasRepositoriosVenta(
                sp.GetRequiredService<IVentaRepositorio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Cliente.Dominio.Repositorios.IClienteRepositorio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Cliente.Dominio.Repositorios.IIntervinienteRepositorio>(),
                sp.GetRequiredService<IDocumentoRepositorio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Cliente.Dominio.Repositorios.IMetodoPagoClienteRepositorio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Cliente.Dominio.Repositorios.IContactoRepositorio>(),
                sp.GetRequiredService<IInmuebleRepositorio>()));
        
        services.AddScoped<DependenciasGrpcClientes>(sp =>
            new DependenciasGrpcClientes(
                sp.GetRequiredService<SaludSa.Compartido.Grpc.Clientes.IUsuariosGrpcClient>(),
                sp.GetRequiredService<SaludSa.Compartido.Grpc.Clientes.ICatalogosGrpcClient>()));
        
        services.AddScoped<DependenciasServiciosPreparacionDatos>(sp =>
            new DependenciasServiciosPreparacionDatos(
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IPreparacionDatosUbicacionServicio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IPreparacionDatosContactoServicio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IPreparacionDatosMetodoPagoServicio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IPreparacionDatosFacturacionServicio>()));
        
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IDependenciasServiciosObtencionDatos, DependenciasServiciosObtencionDatos>(sp =>
            new DependenciasServiciosObtencionDatos(
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionDatosVentaServicio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionDatosEmpresaServicio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionDatosClienteServicio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionMetodosPagoServicio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionDatosPlanServicio>()));
        
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IDependenciasRepositoriosCertificado, DependenciasRepositoriosCertificado>(sp =>
            new DependenciasRepositoriosCertificado(
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Dominio.Repositorios.IVentaRepositorio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Cliente.Dominio.Repositorios.IIntervinienteRepositorio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Dominio.Repositorios.IDocumentoRepositorio>()));

        services.AddScoped<DependenciasDigitalizacionGrpc>(sp =>
            new DependenciasDigitalizacionGrpc(
                sp.GetRequiredService<IIntervinienteRepositorio>(),
                sp.GetRequiredService<IClienteRepositorio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Dominio.Repositorios.IDocumentoRepositorio>(),
                sp.GetRequiredService<IServicioCatalogos>()));

        services.AddScoped<DependenciasConsultaDigitalizacionControlador>(sp =>
            new DependenciasConsultaDigitalizacionControlador(
                sp.GetRequiredService<IConsultarDigitalizacionCasoDeUso>(),
                sp.GetRequiredService<IObtenerNombreArchivoPorIdVentaCasoDeUso>(),
                sp.GetRequiredService<IObtenerIdContratoAffinityPorIdVentaCasoDeUso>()));

        services.AddScoped<DependenciasDocumentosDigitalizacionControlador>(sp =>
            new DependenciasDocumentosDigitalizacionControlador(
                sp.GetRequiredService<ConsultarDocumentosCasoDeUso>(),
                sp.GetRequiredService<CrearDocumentoCasoDeUso>(),
                sp.GetRequiredService<EliminarDocumentoCasoDeUso>(),
                sp.GetRequiredService<IObtenerPdfDocumentoPorIdDocumentoCasoDeUso>(),
                sp.GetRequiredService<ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso>()));

        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IDependenciasRegistroAffinity, DependenciasRegistroAffinity>(sp =>
            new DependenciasRegistroAffinity
            {
                IntervinienteRepositorio = sp.GetRequiredService<SaludSa.Ventas.Core.Cliente.Dominio.Repositorios.IIntervinienteRepositorio>(),
                InmuebleRepositorio = sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Dominio.Repositorios.IInmuebleRepositorio>(),
                CatalogosGrpcClient = sp.GetRequiredService<SaludSa.Compartido.Grpc.Clientes.ICatalogosGrpcClient>(),
                ConversionCodigosAffinityServicio = sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IConversionCodigosAffinityServicio>(),
                ServiciosPreparacionDatos = sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IDependenciasServiciosPreparacionDatos>(),
                ConstruccionRequestServicio = sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IConstruccionRequestServicio>(),
                ObtencionDatosPlanServicio = sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionDatosPlanServicio>(),
                ServicioUsuarios = sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Dominio.Servicios.IServicioUsuarios>(),
                ObtencionMetodosPagoServicio = sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionMetodosPagoServicio>(),
                ObtencionDatosClienteServicio = sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionDatosClienteServicio>(),
                ClienteRepositorio = sp.GetRequiredService<SaludSa.Ventas.Core.Cliente.Dominio.Repositorios.IClienteRepositorio>(),
                RepositorioFactory = sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IRepositorioFactory>(),
                ObtencionEmailContactoServicio = sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionEmailContactoServicio>(),
                ObtencionVendedorAffinityServicio = sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionVendedorAffinityServicio>()
            });
        
        services.AddScoped<DependenciasConfiguracionAffinity>(sp =>
            new DependenciasConfiguracionAffinity(
                sp.GetRequiredService<IHttpClientFactory>(),
                sp.GetRequiredService<IConfiguration>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionEmailContactoServicio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionVendedorAffinityServicio>()));
        
        // Registrar servicios refactorizados
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionDatosVentaServicio, ObtencionDatosVentaServicio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionDatosEmpresaServicio, ObtencionDatosEmpresaServicio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionDatosClienteServicio, ObtencionDatosClienteServicio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionMetodosPagoServicio>(sp =>
            new ObtencionMetodosPagoServicio(
                sp.GetRequiredService<DependenciasRepositoriosVenta>(),
                sp.GetRequiredService<SaludSa.Compartido.Grpc.Clientes.ISeguridadGrpcClient>(),
                sp.GetRequiredService<SaludSa.Compartido.Grpc.Clientes.ICatalogosGrpcClient>(),
                sp.GetRequiredService<SaludSa.Compartido.Logging.Abstractions.ILoggerPort>()));
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionDatosPlanServicio, ObtencionDatosPlanServicio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IConversionCodigosAffinityServicio, ConversionCodigosAffinityServicio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IPreparacionDatosUbicacionServicio, PreparacionDatosUbicacionServicio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IPreparacionDatosContactoServicio, PreparacionDatosContactoServicio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionEmailContactoServicio, ObtencionEmailContactoServicio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionVendedorAffinityServicio, ObtencionVendedorAffinityServicio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IPreparacionDatosMetodoPagoServicio, PreparacionDatosMetodoPagoServicio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IPreparacionDatosFacturacionServicio, PreparacionDatosFacturacionServicio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IConstruccionRequestServicio, ConstruccionRequestServicio>();
        
        // Factory para crear repositorios (para paralelización)
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IRepositorioFactory, Servicios.RepositorioFactory>();
        
        // Dependencias agrupadas de servicios de preparación de datos
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IDependenciasServiciosPreparacionDatos, DependenciasServiciosPreparacionDatos>(sp =>
            new DependenciasServiciosPreparacionDatos(
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IPreparacionDatosUbicacionServicio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IPreparacionDatosContactoServicio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IPreparacionDatosMetodoPagoServicio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IPreparacionDatosFacturacionServicio>()));
        
        // Dependencias adicionales para EnriquecerCertificadoRequestDesdeVentaCasoDeUso
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IDependenciasAdicionalesEnriquecerCertificado, DependenciasAdicionalesEnriquecerCertificado>(sp =>
            new DependenciasAdicionalesEnriquecerCertificado(
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IRepositorioFactory>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Cliente.Dominio.Repositorios.IContactoRepositorio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Cliente.Dominio.Repositorios.IClienteRepositorio>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Dominio.Servicios.IServicioCatalogos>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Dominio.Servicios.IServicioUsuarios>(),
                sp.GetRequiredService<SaludSa.Ventas.Core.Certificado.Dominio.Repositorios.IInmuebleRepositorio>()));

        // Casos de uso especializados para obtención de datos adicionales
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtenerDatosAdicionalesBienesCasoDeUso, SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso.ObtenerDatosAdicionalesBienesCasoDeUso>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso, SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso.ObtenerDatosAdicionalesPersonaContratanteDiferenteCasoDeUso>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUso, SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso.ObtenerDatosAdicionalesPersonaContratanteIgualCasoDeUso>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtenerDatosAdicionalesFactory, SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso.ObtenerDatosAdicionalesFactory>();
        
        // Servicios extraídos para reutilización entre ambos orquestadores
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionDatosAgenciaAsesorServicio, SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.ObtencionDatosAgenciaAsesorServicio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionDatosCatalogoCertificadoServicio, SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.ObtencionDatosCatalogoCertificadoServicio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IObtencionDatosIntervinientesServicio, SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.ObtencionDatosIntervinientesServicio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IDependenciasServiciosEnriquecimientoCertificado, DependenciasServiciosEnriquecimientoCertificado>();

        // Casos de uso de Certificados (orquestadores)
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IEnriquecerCertificadoRequestDesdeVentaServicio, SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso.EnriquecerCertificadoRequestDesdeVentaCasoDeUso>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IEnriquecerCertificadoRequestDesdeVentaConRegistroServicio, SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso.EnriquecerCertificadoRequestDesdeVentaConRegistroCasoDeUso>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IRegistroAffinityServicio, SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso.RegistroAffinityCasoDeUso>();
        
        // Servicio para ventas en Affinity (registro de personas y propiedades)
        services.AddScoped<IServicioVentaAffinity, ServicioVentaAffinity>();

        services.AddScoped<IServicioVentasRealizadas, ServicioVentasRealizadas>();

        services.AddScoped<IServicioVenta, ServicioVenta>();
        services.AddScoped<IServicioVentasPendientes, ServicioVentasPendientes>();        
                // Registrar repositorios
        services.AddScoped<IVentaRepositorio, VentaRepositorio>();
        services.AddScoped<SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios.IVentasPeriodoServicio, Servicios.VentasPeriodoServicio>();
        services.AddScoped<IVentasRealizadasRepositorio, VentasRealizadasRepositorio>();
        services.AddScoped<IVentasPendientesRepositorio, VentasPendientesRepositorio>();
        services.AddScoped<IMetodoPagoRepositorio, MetodoPagoRepositorio>();
        services.AddScoped<IDocumentoRepositorio, DocumentoRepositorio>();
        services.AddScoped<IInmuebleRepositorio, InmuebleRepositorio>();

        // Repositorios de Cliente
        services.AddScoped<SaludSa.Ventas.Core.Cliente.Dominio.Repositorios.IIntervinienteRepositorio, Repositorios.IntervinienteRepositorio>();
        services.AddScoped<SaludSa.Ventas.Core.Cliente.Dominio.Repositorios.IClienteRepositorio, Repositorios.ClienteRepositorio>();
        services.AddScoped<SaludSa.Ventas.Core.Cliente.Dominio.Repositorios.IContactoRepositorio, Repositorios.ContactoRepositorio>();
        services.AddScoped<SaludSa.Ventas.Core.Cliente.Dominio.Repositorios.IClienteDireccionRepositorio, Repositorios.ClienteDireccionRepositorio>();
        services.AddScoped<SaludSa.Ventas.Core.Cliente.Dominio.Repositorios.IMetodoPagoClienteRepositorio, Repositorios.MetodoPagoClienteRepositorio>();

        // Repositorios de Zonificación de Venta
        services.AddScoped<IZonificacionVentaRepositorio, Repositorios.ZonificacionVentaRepositorio>();
        services.AddScoped<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto, IncentivosPorAgenciaZonificacionNombrePerfilAdaptador>();

        // Repositorios de Gestión Ficha Cliente
        services.AddScoped<IControlCalidadClienteRepositorio, Repositorios.ControlCalidadClienteRepositorio>();
        services.AddScoped<ICancelacionesClienteRepositorio, Repositorios.CancelacionesClienteRepositorio>();
        services.AddScoped<IServicioClienteRepositorio, Repositorios.ServicioClienteRepositorio>();

        // Manejadores Ficha Cliente Call Center (dinámico): cada uno implementa IFichaClienteCallCenterManejador.
        // El orden de la cadena es el orden de registro. Añadir un nuevo servicio = registrar aquí.
        services.AddScoped<IFichaClienteCallCenterManejador, IncidentesCallCenterManejador>();
        services.AddScoped<IFichaClienteCallCenterManejador, CancelacionesCallCenterManejador>();
        services.AddScoped<IFichaClienteCallCenterManejador, ControlCalidadCallCenterManejador>();
        services.AddScoped<IFichaClienteCallCenterManejador, CitasCallCenterManejador>();
        services.AddScoped<IFichaClienteCallCenterManejador, ServicioClienteCallCenterManejador>();
        services.AddScoped<IFichaClienteCallCenterManejador, WelcomeCampaignCallCenterManejador>();
        services.AddScoped<IFichaClienteCallCenterManejador, ComplaintCallCenterManejador>();

        services.AddScoped<IVentasApiCliente, VentasApiCliente>();
        services.AddScoped<IVentasPendientesApiCliente, VentasPendientesApiCliente>();
        services.AddScoped<IVentaRealizadaApiCliente, VentaRealizadaApiCliente>();

        // Incentivos: motor de reglas (gRPC) y parametrización en BDD
        services.Configure<CalcularIncentivoReglaClienteOpciones>(
            configuration.GetSection(CalcularIncentivoReglaClienteOpciones.Seccion));
        var motorReglasGrpcUrl = (configuration["gRPC:ConexionExternaUrl"])?.Trim();
        if (string.IsNullOrWhiteSpace(motorReglasGrpcUrl))
            throw new InvalidOperationException(
                "Debe configurar la URL del Motor de Reglas (gRPC). Agregue 'Incentivos:ConexionExterna:BaseUrl' o 'gRPC:ConexionExternaUrl' en appsettings.");
        services.AgregarClienteGrpcMotorReglas(motorReglasGrpcUrl.TrimEnd('/'));
        services.AddScoped<ICalcularIncentivoReglaCliente, CalcularIncentivoReglaCliente>();
        services.AddScoped<IParametrizacionIncentivoRepositorio, Repositorios.ParametrizacionIncentivoRepositorio>();
        services.AddScoped<IPresupuestoRepositorio, PresupuestoRepositorio>();
        services.AddScoped<Core.Incentivo.Aplicacion.Puertos.IIncentivosVentasRepositorio, Repositorios.Incentivos.IncentivosVentasRepositorio>();
        services.AddScoped<IPresupuestoIncentivosConsultaRepositorio, Repositorios.PresupuestoIncentivosConsultaRepositorio>();
        services.AddScoped<IIncentivosPuntosConsultaRepositorio>(sp =>
            new IncentivosPuntosConsultaRepositorio(
                new IncentivosPuntosConsultaRepositorioDependencias(
                    sp.GetRequiredService<IZonificacionVentaRepositorio>(),
                    sp.GetRequiredService<IParametrizacionIncentivoRepositorio>(),
                    sp.GetRequiredService<IIncentivosVentasRepositorio>(),
                    sp.GetRequiredService<IServicioUsuarios>(),
                    sp.GetRequiredService<IServicioCatalogos>(),
                    sp.GetRequiredService<ICalcularIncentivoReglaCliente>(),
                    sp.GetRequiredService<SaludSa.Compartido.Aplicacion.Abstracciones.IObtenerNombresPerfilesPorIds>(),
                    sp.GetRequiredService<IPresupuestoIncentivosConsultaRepositorio>()),
                sp.GetRequiredService<SaludSa.Compartido.Logging.Abstractions.ILoggerPort>()));
        services.AddScoped<IPresupuestoRepositorio, Repositorios.PresupuestoRepositorio>();
        services.AddScoped<IObtenerAgregacionResumenIncentivosVentasMensualPort, ObtenerAgregacionResumenIncentivosVentasMensualAdaptador>();
        services.AddScoped<IConsultarResumenIncentivosVentasMensualEnAmbitoAisladoCasoDeUso, ConsultarResumenIncentivosVentasMensualEnAmbitoAisladoEjecutor>();
        services.AddScoped<IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio, IncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio>();

        // Incentivos por agencia: concretos de tabla (también resueltos por IEnumerable<IIncentivosPorAgenciaTablaManejador>)
        services.AddScoped<ManejadorGenerarFilasMensualesIncentivosPorAgencia>();
        services.AddScoped<ManejadorCargaDatosFuenteIncentivosPorAgencia>();
        services.AddScoped<ManejadorAgregarFilaTotalesIncentivosPorAgencia>();
        services.AddScoped<IIncentivosPorAgenciaTablaManejador>(sp =>
            sp.GetRequiredService<ManejadorGenerarFilasMensualesIncentivosPorAgencia>());
        services.AddScoped<IIncentivosPorAgenciaTablaManejador>(sp =>
            sp.GetRequiredService<ManejadorCargaDatosFuenteIncentivosPorAgencia>());
        services.AddScoped<IIncentivosPorAgenciaTablaManejador>(sp =>
            sp.GetRequiredService<ManejadorAgregarFilaTotalesIncentivosPorAgencia>());

        // Registrar servicios de Digitalización
        services.AddScoped<SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios.IServicioValidacionDigitalizacion, ServicioValidacionDigitalizacion>();
        services.AddScoped<SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios.IServicioValidacionArchivo, ServicioValidacionArchivo>();
        services.AddScoped<SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios.IServicioAlmacenamientoArchivo, ServicioAlmacenamientoArchivo>();
        services.AddScoped<SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios.IServicioEtapaVenta, ServicioEtapaVenta>();
        services.AddScoped<SaludSa.Ventas.Core.Digitalizacion.Dominio.Servicios.ICrearEstructuraVirtualBlobDigitalizacionServicio, ServicioCrearEstructuraVirtualBlobDigitalizacion>();

        // Adaptador para actualizar número de certificado en tablas de reportes
        services.AddScoped<IActualizarNumeroCertificadoReportesServicio, ActualizarNumeroCertificadoReportesAdaptador>();

        // Servicio para exportar ventas a Excel
        services.AddScoped<IExportarVentasExcelServicio, ExportarVentasExcelServicio>();
        // Casos de uso orquestados (requieren DbContext directamente)
        // Casos de uso de Ventas (Certificado)
        services.AddScoped<Core.Certificado.Aplicacion.Ventas.CasosDeUso.GuardarVentaCompletaCasoDeUso>();
        services.AddScoped<Core.Certificado.Aplicacion.Ventas.CasosDeUso.RenovarVentaCasoDeUso>();
        services.AddScoped<Core.Certificado.Aplicacion.Ventas.CasosDeUso.ConsultarDireccionesBienesActivasCasoDeUso>();
        
        // Casos de uso de Intervinientes (Cliente)
        services.AddScoped<Core.Cliente.Aplicacion.Intervinientes.CasosDeUso.GuardarIntervinienteCompletaCasoDeUso>();
        services.AddScoped<Core.Cliente.Aplicacion.Intervinientes.CasosDeUso.ActualizarIntervinienteCompletaCasoDeUso>();
        
        // Caso de uso orquestado con interfaz (Puerto)
        services.AddScoped<IConsultarVentasCompletasCasoDeUso, Core.Certificado.Aplicacion.Ventas.CasosDeUso.ConsultarVentasCompletasOrquestadoCasoDeUso>();

        RegistrarCachéIncentivosPuntosRedis(services, configuration);

        return services;
    }

    private static void RegistrarCachéIncentivosPuntosRedis(
        IServiceCollection services,
        IConfiguration configuration)
    {
        var redisConexion = configuration["Affinity:Redis"]?.Trim()
            ?? configuration.GetConnectionString("Redis")?.Trim();

        if (string.IsNullOrEmpty(redisConexion))
        {
            services.AddSingleton<IIncentivosPuntosRespuestaCachePuerto, IncentivosPuntosRespuestaCacheNula>();
        }
        else
        {
            services.AddSingleton<IConnectionMultiplexer>(_ =>
            {
                var opcionesRedis = ConfigurationOptions.Parse(redisConexion);
                opcionesRedis.AbortOnConnectFail = false;
                opcionesRedis.ConnectTimeout = 10_000;
                opcionesRedis.SyncTimeout = 5_000;
                return ConnectionMultiplexer.Connect(opcionesRedis);
            });
            services.AddSingleton<IIncentivosPuntosRespuestaCachePuerto, ServicioRedisIncentivosPuntosRespuestaCache>();
        }
    }
}
