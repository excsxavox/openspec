using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using SaludSa.Compartido.Aplicacion.Abstracciones;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Compartido.Grpc.Clientes;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Ventas.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Intervinientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Clientes.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Contactos.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Cliente.Aplicacion.MetodosPago;
using SaludSa.Ventas.Core.Cliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Documentos.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Inmuebles.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Digitalizacion.Aplicacion.Puertos;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Nucleo.Venta.Aplicacion.Puertos;
using SaludSa.Ventas.Core.ZonificacionVenta.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.GestionFichaCliente.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Proveedores.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Proveedores.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Certificado.Dominio.Servicios;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CadenaResponsabilidad;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.CasosDeUso;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Dependencias;
using SaludSa.Ventas.Core.Incentivo.Aplicacion.Puertos;
using SaludSa.Ventas.Core.Incentivo.Dominio.Repositorios;

namespace SaludSa.Ventas.Core;

public static class InyeccionDependencias
{
    /// <summary>
    /// Registra servicios de la capa Core (Casos de Uso con sus puertos de entrada)
    /// </summary>
    public static IServiceCollection AgregarNucleoVentas(this IServiceCollection services)
    {
        // Casos de uso de Intervinientes (Renombrado de Personas para mejor entendimiento de negocio)
        services.AddScoped<ConsultarIntervinientesCasoDeUso>();
        // Nota: Obtener, Crear, Actualizar, Eliminar individuales aún no están implementados
        // Se usan los casos de uso orquestados en Infraestructura

        // Casos de uso orquestados de Intervinientes (solo consulta, guardar está en Infraestructura)
        services.AddScoped<ConsultarIntervinientesCompletasCasoDeUso>();

        // Casos de uso de Clientes
        services.AddScoped<ConsultarClientesCasoDeUso>();
        services.AddScoped<BuscarClientesCasoDeUso>();
        services.AddScoped<IBuscarClientePorContratanteTitularCasoDeUso, BuscarClientePorContratanteTitularCasoDeUso>();
        services.AddScoped<ObtenerClienteCasoDeUso>();
        services.AddScoped<CrearClienteCasoDeUso>();
        services.AddScoped<ActualizarClienteCasoDeUso>();
        services.AddScoped<EliminarClienteCasoDeUso>();

        // Casos de uso de Contactos
        services.AddScoped<ConsultarContactosCasoDeUso>();
        services.AddScoped<ObtenerContactoCasoDeUso>();
        services.AddScoped<CrearContactoCasoDeUso>();
        services.AddScoped<ActualizarContactoCasoDeUso>();
        services.AddScoped<EliminarContactoCasoDeUso>();

        // Casos de uso de Ventas
        services.AddScoped<ConsultarVentasCasoDeUso>();
        services.AddScoped<ConsultarVentasCompletasCasoDeUso>();
        services.AddScoped<ConsultarVentasConClienteCasoDeUso>();
        services.AddScoped<IConsultarMetricasVentasCasoDeUso, ConsultarMetricasVentasCasoDeUso>();
        services.AddScoped<IResolvedorPerfilMetricasVentas, ResolvedorPerfilMetricasVentas>();
        services.AddScoped<IConsultarMetricasVentasDashboardCasoDeUso, ConsultarMetricasVentasDashboardCasoDeUso>();
        services.AddScoped<IConsultarActividadRecienteCasoDeUso, ConsultarActividadRecienteCasoDeUso>();
        services.AddScoped<IConsultarDatosClientePorSponsorCasoDeUso, ConsultarDatosClientePorSponsorCasoDeUso>();
        services.AddScoped<IConsultarInfoClienteCasoDeUso, ConsultarInfoClienteCasoDeUso>();
        services.AddScoped<IConsultarProductosClienteCasoDeUso, ConsultarProductosClienteCasoDeUso>();
        services.AddScoped<IConsultarPagosInstalmentosCasoDeUso, ConsultarPagosInstalmentosCasoDeUso>();
        services.AddScoped<IConsultarClientesListadoCasoDeUso, ConsultarClientesListadoCasoDeUso>();
        services.AddScoped<IConsultarSponsorsPorClienteCasoDeUso, ConsultarSponsorsPorClienteCasoDeUso>();
        services.AddScoped<IObtenerFichaVentaClienteCasoDeUso, ObtenerFichaVentaClienteCasoDeUso>();
        services.AddScoped(sp => new RepositoriosDetalleVentaFichaCliente(
            sp.GetRequiredService<IVentaRepositorio>(),
            sp.GetRequiredService<IInmuebleRepositorio>(),
            sp.GetRequiredService<IClienteRepositorio>(),
            sp.GetRequiredService<IIntervinienteRepositorio>(),
            sp.GetRequiredService<IContactoRepositorio>()));
        services.AddScoped<IObtenerDetalleVentaFichaClienteCasoDeUso, ObtenerDetalleVentaFichaClienteCasoDeUso>();
        services.AddScoped<IConsultarContrapartesFichaCasoDeUso, ConsultarContrapartesFichaCasoDeUso>();
        services.AddScoped<ObtenerVentaCasoDeUso>();
        services.AddScoped<ObtenerVentaCompletaPorIdCasoDeUso>();
        services.AddScoped<CrearVentaCasoDeUso>();
        services.AddScoped<ActualizarVentaCasoDeUso>();
        services.AddScoped<EliminarVentaCasoDeUso>();
        
        // Casos de uso de Ventas con interfaces (Puertos)
        services.AddScoped<IConsultarVentasConClienteCasoDeUso, ConsultarVentasConClienteCasoDeUso>();
        services.AddScoped<ICambiarEstadoVentaCasoDeUso, CambiarEstadoVentaCasoDeUso>();
        services.AddScoped<IConsultarVentasPendientesCasoDeUso, ConsultarVentasPendientesCasoDeUso>();
        services.AddScoped<IReabrirVentaPendienteCasoDeUso, ReabrirVentaPendienteCasoDeUso>();
        services.AddScoped<IConsultarVentasRealizadasCasoDeUso, ConsultarVentasRealizadasCasoDeUso>();
        services.AddScoped<ICambiarPlanCasoDeUso, CambiarPlanCasoDeUso>();

        // Casos de uso de Documentos
        services.AddScoped<ConsultarDocumentosCasoDeUso>();
        services.AddScoped<ObtenerDocumentoCasoDeUso>();
        services.AddScoped<CrearDocumentoCasoDeUso>();
        services.AddScoped<ActualizarDocumentoCasoDeUso>();
        services.AddScoped<EliminarDocumentoCasoDeUso>();
        services.AddScoped<IObtenerPdfDocumentoPorIdVentasCasoDeUso, ObtenerPdfDocumentoPorIdVentasCasoDeUso>();
        services.AddScoped<IObtenerPdfDocumentoPorIdDocumentoCasoDeUso, ObtenerPdfDocumentoPorIdDocumentoCasoDeUso>();

        // Casos de uso de MetodosPago
        services.AddScoped<IConsultarMetodosPagoCasoDeUso, ConsultarMetodosPagoCasoDeUso>();
        services.AddScoped<IAgregarMetodoPagoCasoDeUso, AgregarMetodoPagoCasoDeUso>();
        services.AddScoped<IActualizarMetodoPagoCasoDeUso, ActualizarMetodoPagoCasoDeUso>();
        services.AddScoped<IEliminarMetodoPagoCasoDeUso, EliminarMetodoPagoCasoDeUso>();

        // Casos de uso de MetodosPago Cliente
        services.AddScoped<IConsultarMetodosPagoClienteCasoDeUso, ConsultarMetodosPagoClienteCasoDeUso>();
        services.AddScoped<IAgregarMetodoPagoClienteCasoDeUso, AgregarMetodoPagoClienteCasoDeUso>();
        services.AddScoped<IActualizarMetodoPagoClienteCasoDeUso, ActualizarMetodoPagoClienteCasoDeUso>();
        services.AddScoped<IObtenerMetodosPagoPorCedulaCasoDeUso, ObtenerMetodosPagoPorCedulaCasoDeUso>();

        // Casos de uso de Inmuebles
        services.AddScoped<ConsultarInmueblesCasoDeUso>();
        services.AddScoped<ObtenerInmuebleCasoDeUso>();
        services.AddScoped<CrearInmuebleCasoDeUso>();
        services.AddScoped<ActualizarInmuebleCasoDeUso>();
        services.AddScoped<EliminarInmuebleCasoDeUso>();

        // Casos de uso de Ventas con Cliente
        services.AddScoped<CrearVentaConClienteRepositoriosCliente>();
        services.AddScoped<CrearVentaConClienteCasoDeUso>();
        services.AddScoped<ObtenerClientePorCedulaCasoDeUso>();
        services.AddScoped<ProcesadorClienteHelper>();
        services.AddScoped<CreadorVentaCompletaHelper>(sp =>
        {
            var context = new CreadorVentaCompletaContext(
                sp.GetRequiredService<IVentaRepositorio>(),
                sp.GetRequiredService<IMetodoPagoRepositorio>(),
                sp.GetRequiredService<IDocumentoRepositorio>(),
                sp.GetRequiredService<IInmuebleRepositorio>(),
                sp.GetRequiredService<IMetodoPagoClienteRepositorio>(),
                sp.GetRequiredService<IAgregarMetodoPagoClienteCasoDeUso>(),
                sp.GetRequiredService<ISeguridadGrpcClient>());
            return new CreadorVentaCompletaHelper(context);
        });
        
        // Servicios de procesamiento HTML de Certificados
        services.AddSingleton<IServicioProcesamientoHtml, ServicioProcesamientoHtml>();
        services.AddSingleton<IServicioMarcaAgua, ServicioMarcaAgua>();
        services.AddScoped<IServicioReemplazoVariables, ServicioReemplazoVariables>();
        
        // Casos de uso de Certificados
        services.AddScoped<IGenerarCertificadoCasoDeUso, GenerarCertificadoCasoDeUso>();
        services.AddScoped<IObtenerCertificadoExistenteCasoDeUso, ObtenerCertificadoExistenteCasoDeUso>();
        services.AddScoped<IProcesarSalidaPdfCasoDeUso, ProcesarSalidaPdfCasoDeUso>();
        services.AddScoped(sp => new ServiciosEnriquecimientoCertificado(
            sp.GetRequiredService<IEnriquecerCertificadoRequestDesdeVentaServicio>(),
            sp.GetRequiredService<IEnriquecerCertificadoRequestDesdeVentaConRegistroServicio>()));
        services.AddScoped(sp => new DependenciasSoporteOrquestacionCertificado(
            sp.GetRequiredService<IConfiguration>(),
            sp.GetRequiredService<IAprovisionarEstructuraBlobDigitalizacionCertificadoServicio>(),
            sp.GetRequiredService<ILoggerPort>()));
        services.AddScoped<IOrquestarGeneracionCertificadoCasoDeUso, OrquestarGeneracionCertificadoCasoDeUso>();
        
        // Servicios de aplicación de Certificados (orquestadores)
        // Las implementaciones están en Infraestructura
        
        // Casos de uso de Digitalización (con puerto de entrada)
        services.AddScoped<ICargarCertificadoFirmadoCasoDeUso, CargarCertificadoFirmadoCasoDeUso>();
        services.AddScoped<IConsultarEstadoCertificadoCasoDeUso, ConsultarEstadoCertificadoCasoDeUso>();
        services.AddScoped<IConsultarDigitalizacionCasoDeUso, ConsultarDigitalizacionCasoDeUso>();
        services.AddScoped<IObtenerNombreArchivoPorIdVentaCasoDeUso, ObtenerNombreArchivoPorIdVentaCasoDeUso>();
        services.AddScoped<IObtenerIdContratoAffinityPorIdVentaCasoDeUso, ObtenerIdContratoAffinityPorIdVentaCasoDeUso>();
        services.AddScoped<ICrearEstructuraCarpetasBlobDigitalizacionCasoDeUso, CrearEstructuraCarpetasBlobDigitalizacionCasoDeUso>();

        // Casos de uso de Ventas Affinity (registro directo en Affinity)
        services.AddScoped<IRegistrarPersonaAffinityCasoDeUso, RegistrarPersonaAffinityCasoDeUso>();
        services.AddScoped<IRegistrarPropiedadAffinityCasoDeUso, RegistrarPropiedadAffinityCasoDeUso>();

        // Casos de uso de Zonificación de Venta
        services.AddScoped<ConsultarZonificacionVentaCasoDeUso>();
        services.AddScoped<ObtenerZonificacionVentaCasoDeUso>();
        services.AddScoped<CrearZonificacionVentaCasoDeUso>();
        services.AddScoped<ActualizarZonificacionVentaCasoDeUso>();
        services.AddScoped<EliminarZonificacionVentaCasoDeUso>();
        services.AddScoped<ObtenerZonificacionesPorUsuarioCasoDeUso>();

        // Casos de uso de Gestión Ficha Cliente
        services.AddScoped<IConsultarControlCalidadClienteCasoDeUso, ConsultarControlCalidadClienteCasoDeUso>();
        services.AddScoped<IConsultarCancelacionesClienteCasoDeUso, ConsultarCancelacionesClienteCasoDeUso>();
        services.AddScoped<IConsultarServicioClienteCasoDeUso, ConsultarServicioClienteCasoDeUso>();
        services.AddScoped<IConsultarDatosClienteProveedorCasoDeUso, ConsultarDatosClienteProveedorCasoDeUso>();
        services.AddScoped<ICrearSolicitudAsistenciaCasoDeUso, CrearSolicitudAsistenciaCasoDeUso>();

        // Ficha Cliente Call Center: caso de uso que resuelve IdAffinity y ejecuta cadena de manejadores (manejadores registrados en Infra)
        services.AddScoped<IObtenerFichaClienteCallCenterCasoDeUso, ObtenerFichaClienteCallCenterCasoDeUso>();

        // Casos de uso de Incentivos (reporte internacional vía incentivos por puntos en BDD)
        services.AddScoped<IncentivosPorAgenciaConsultaDependenciasTabla>(sp =>
            new IncentivosPorAgenciaConsultaDependenciasTabla(
                sp.GetServices<IIncentivosPorAgenciaTablaManejador>(),
                sp.GetRequiredService<IVentasPeriodoServicio>(),
                sp.GetRequiredService<IIncentivosPorAgenciaVentasPrimeraCuotaCubPrecargaServicio>(),
                sp.GetRequiredService<IParametrizacionIncentivoRepositorio>()));
        services.AddScoped<IncentivosPorAgenciaConsultaDependenciasServicios>(sp =>
            new IncentivosPorAgenciaConsultaDependenciasServicios(
                sp.GetRequiredService<IServicioUsuarios>(),
                sp.GetRequiredService<IServicioCatalogos>(),
                sp.GetRequiredService<IPresupuestoRepositorio>(),
                sp.GetRequiredService<IIncentivosPorAgenciaZonificacionNombrePerfilPuerto>(),
                sp.GetRequiredService<IObtenerNombresPerfilesPorIds>()));
        services.AddScoped<IConsultarIncentivosPorAgenciaCasoDeUso, ConsultarIncentivosPorAgenciaCasoDeUso>();
        services.AddScoped<IConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso, ConsultarIncentivosMisVentasCobrosAgrupacionDetalleCasoDeUso>();
        services.AddScoped<IConsultarResumenIncentivosVentasMensualCasoDeUso, ConsultarResumenIncentivosVentasMensualCasoDeUso>();
        services.AddScoped<IConsultarResumenIncentivosVentasPorPeriodoCasoDeUso, ConsultarResumenIncentivosVentasPorPeriodoCasoDeUso>();
        services.AddScoped<IConsultarIncentivosPuntosCasoDeUso, ConsultarIncentivosPuntosCasoDeUso>();

        // Registrar dependencias agrupadas para ConsultarProductosClienteCasoDeUso
        services.AddScoped<Certificado.Aplicacion.Dependencias.RepositoriosProductosCliente>(sp =>
            new Certificado.Aplicacion.Dependencias.RepositoriosProductosCliente(
                sp.GetRequiredService<IVentaRepositorio>(),
                sp.GetRequiredService<IDocumentoRepositorio>(),
                sp.GetRequiredService<Cliente.Dominio.Repositorios.IIntervinienteRepositorio>(),
                sp.GetRequiredService<Cliente.Dominio.Repositorios.IClienteRepositorio>()));

        // Registrar dependencias agrupadas para ConsultarInfoClienteCasoDeUso (S107: máximo 7 parámetros)
        services.AddScoped<Certificado.Aplicacion.Dependencias.RepositoriosInfoCliente>(sp =>
            new Certificado.Aplicacion.Dependencias.RepositoriosInfoCliente(
                sp.GetRequiredService<Cliente.Dominio.Repositorios.IIntervinienteRepositorio>(),
                sp.GetRequiredService<Cliente.Dominio.Repositorios.IClienteRepositorio>(),
                sp.GetRequiredService<Cliente.Dominio.Repositorios.IContactoRepositorio>(),
                sp.GetRequiredService<Cliente.Dominio.Repositorios.IClienteDireccionRepositorio>()));

        // Registrar RepositoriosCliente para reducir duplicación entre casos de uso
        services.AddScoped<RepositoriosCliente>(sp =>
            new RepositoriosCliente(
                sp.GetRequiredService<IInmuebleRepositorio>(),
                sp.GetRequiredService<Cliente.Dominio.Repositorios.IClienteRepositorio>(),
                sp.GetRequiredService<Cliente.Dominio.Repositorios.IIntervinienteRepositorio>(),
                sp.GetRequiredService<Cliente.Dominio.Repositorios.IContactoRepositorio>(),
                sp.GetService<Cliente.Dominio.Repositorios.IMetodoPagoClienteRepositorio>()));

        return services;
    }
}