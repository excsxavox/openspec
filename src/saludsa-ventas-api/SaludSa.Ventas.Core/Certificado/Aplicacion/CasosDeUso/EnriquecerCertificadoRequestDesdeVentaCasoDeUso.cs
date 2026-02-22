using Microsoft.Extensions.Logging;
using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para enriquecer un GenerarCertificadoRequest desde los datos de una venta existente.
/// Este caso de uso orquesta las llamadas a servicios especializados para obtener y preparar los datos necesarios.
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaCasoDeUso : IEnriquecerCertificadoRequestDesdeVentaServicio
{
    private readonly IDependenciasRepositoriosCertificado _repositorios;
    private readonly IDependenciasServiciosObtencionDatos _serviciosObtencionDatos;
    private readonly IConstruccionRequestServicio _construccionRequestServicio;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly ILogger<EnriquecerCertificadoRequestDesdeVentaCasoDeUso>? _loggerConsola;
    private readonly IDependenciasAdicionalesEnriquecerCertificado _dependenciasAdicionales;
    private readonly IObtenerDatosAdicionalesFactory _obtenerDatosAdicionalesFactory;
    private readonly IObtencionDatosAgenciaAsesorServicio _obtencionDatosAgenciaAsesor;

    /// <summary>
    /// Inicializa una nueva instancia del caso de uso para enriquecer un request de certificado desde una venta existente
    /// </summary>
    /// <param name="loggerConsola">Opcional: logger para escribir en consola (p. ej. ILogger de ASP.NET Core).</param>
    public EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
        IDependenciasRepositoriosCertificado repositorios,
        IDependenciasServiciosObtencionDatos serviciosObtencionDatos,
        IConstruccionRequestServicio construccionRequestServicio,
        ILoggerPort loggerEventGrid,
        IDependenciasAdicionalesEnriquecerCertificado dependenciasAdicionales,
        IObtenerDatosAdicionalesFactory obtenerDatosAdicionalesFactory,
        IObtencionDatosAgenciaAsesorServicio obtencionDatosAgenciaAsesor,
        ILogger<EnriquecerCertificadoRequestDesdeVentaCasoDeUso>? loggerConsola = null)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _serviciosObtencionDatos = serviciosObtencionDatos ?? throw new ArgumentNullException(nameof(serviciosObtencionDatos));
        _construccionRequestServicio = construccionRequestServicio ?? throw new ArgumentNullException(nameof(construccionRequestServicio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _loggerConsola = loggerConsola;
        _dependenciasAdicionales = dependenciasAdicionales ?? throw new ArgumentNullException(nameof(dependenciasAdicionales));
        _obtenerDatosAdicionalesFactory = obtenerDatosAdicionalesFactory ?? throw new ArgumentNullException(nameof(obtenerDatosAdicionalesFactory));
        _obtencionDatosAgenciaAsesor = obtencionDatosAgenciaAsesor ?? throw new ArgumentNullException(nameof(obtencionDatosAgenciaAsesor));
    }

    /// <inheritdoc />
    public async Task<GenerarCertificadoRequest> EnriquecerDesdeVentaAsync(
        GenerarCertificadoDesdeVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        _loggerEventGrid.Info(
            "Certificado.Flujo (generar-desde-venta): inicio enriquecimiento sin registro",
            new Dictionary<string, string> { { "IdVentas", request.IdVentas.ToString() } });
        _loggerConsola?.LogInformation(
            "Certificado.Flujo (generar-desde-venta): inicio enriquecimiento sin registro | IdVentas={IdVentas}",
            request.IdVentas);

        // Fase 1: obtener datos básicos de la venta (internamente paraleliza titular + interviniente)
        var datosBasicos = await ObtenerDatosBasicosVentaAsync(request, cancellationToken);
        
        // Fase 2: secuencial para evitar uso concurrente del mismo DbContext
        var datosDocumentoYPago = await ObtenerDatosDocumentoYPagoAsync(request.IdVentas, datosBasicos.Venta, cancellationToken);
        var informacionPlan = await ObtenerInformacionPlanAsync(datosBasicos.Venta, datosBasicos.IdEmpresa, cancellationToken);

        var tipoPlanTexto = informacionPlan.EsPersona ? "Persona" : "Bienes";
        _loggerEventGrid.Info(
            "Certificado.Flujo (generar-desde-venta): tipo de plan resuelto",
            new Dictionary<string, string>
            {
                { "IdVentas", request.IdVentas.ToString() },
                { "TipoPlan", tipoPlanTexto },
                { "NombrePlan", informacionPlan.NombrePlan ?? "(null)" }
            });
        _loggerConsola?.LogInformation(
            "Certificado.Flujo (generar-desde-venta): tipo de plan = {TipoPlan} | IdVentas={IdVentas}, NombrePlan={NombrePlan}",
            tipoPlanTexto,
            request.IdVentas,
            informacionPlan.NombrePlan ?? "(null)");

        // Fase 3: secuencial para evitar uso concurrente del mismo DbContext (datos adicionales y agencia/asesor usan repos)
        string datosAdicionalesFlujo;
        if (!informacionPlan.EsPersona)
            datosAdicionalesFlujo = "Bienes";
        else if (datosBasicos.IdTipoCliente == ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes)
            datosAdicionalesFlujo = "Persona (contratante distinto del titular)";
        else
            datosAdicionalesFlujo = "Persona (contratante igual al titular)";

        _loggerEventGrid.Info(
            "Certificado.Flujo (generar-desde-venta): datos adicionales",
            new Dictionary<string, string> { { "IdVentas", request.IdVentas.ToString() }, { "Flujo", datosAdicionalesFlujo } });
        _loggerConsola?.LogInformation(
            "Certificado.Flujo (generar-desde-venta): datos adicionales = {Flujo} | IdVentas={IdVentas}",
            datosAdicionalesFlujo,
            request.IdVentas);

        var casoDeUsoAdicionales = _obtenerDatosAdicionalesFactory.ObtenerCasoDeUso(
            informacionPlan.EsPersona,
            datosBasicos.IdTipoCliente);
        
        var datosAdicionales = await casoDeUsoAdicionales.ObtenerDatosAdicionalesAsync(
            datosBasicos.Venta,
            datosBasicos.DatosTitular,
            cancellationToken);
        var datosAgenciaAsesor = await _obtencionDatosAgenciaAsesor.ObtenerDatosAgenciaAsesorInmuebleAsync(
            datosBasicos.Venta, cancellationToken);

        // Para planes de bienes: dirección asegurada del inmueble (no la del asegurado/solicitante)
        string? direccionAsegurada = null;
        if (!informacionPlan.EsPersona)
            direccionAsegurada = await ObtenerDireccionAseguradaDesdeInmuebleAsync(request.IdVentas, cancellationToken);
        
        // Fase 4: construir el request enriquecido
        var datosRequest = new DatosRequestEnriquecidoDesdeVenta(
            Request: request,
            Venta: datosBasicos.Venta,
            IdEmpresa: datosBasicos.IdEmpresa,
            IdTipoCliente: datosBasicos.IdTipoCliente,
            DatosTitular: datosBasicos.DatosTitular,
            DatosContratante: datosAdicionales.DatosContratante,
            IntervinienteFacturacion: datosBasicos.IntervinienteFacturacion,
            IdTipoPago: datosDocumentoYPago.IdTipoPago,
            TipoCuenta: datosDocumentoYPago.TipoCuenta,
            NumeroCuenta: datosDocumentoYPago.NumeroCuenta,
            NombrePlan: informacionPlan.NombrePlan,
            IsContentCovered: informacionPlan.IsContentCovered,
            IsStructureCovered: informacionPlan.IsStructureCovered,
            HtmlCoberturas: informacionPlan.HtmlCoberturas,
            NumeroPoliza: datosDocumentoYPago.NumeroPoliza,
            NumeroCertificado: datosDocumentoYPago.NumeroCertificado,
            IdGeneradoPorUsuario: datosDocumentoYPago.IdGeneradoPorUsuario,
            AseguradoNombresCompletos: datosAdicionales.AseguradoNombresCompletos,
            AseguradoEmail: datosAdicionales.AseguradoEmail,
            AseguradoTelefono: datosAdicionales.AseguradoTelefono,
            AseguradoCiudad: datosAdicionales.AseguradoCiudad,
            AseguradoIdentificacion: datosAdicionales.AseguradoIdentificacion,
            SolicitanteDireccion: datosAdicionales.SolicitanteDireccion,
            SolicitanteEmail: datosAdicionales.SolicitanteEmail,
            DireccionAsegurada: direccionAsegurada,
            CiudadAgencia: datosAgenciaAsesor.CiudadAgencia,
            NombreAsesor: datosAgenciaAsesor.NombreAsesor,
            TipoEstructura: datosAgenciaAsesor.TipoEstructura,
            Genero: datosBasicos.DatosTitular.Genero,
            Provincia: datosBasicos.DatosTitular.Provincia,
            FechaFinVigencia: datosBasicos.Venta.CoberturaHasta);
        
        return _construccionRequestServicio.ConstruirRequestDesdeVenta(datosRequest);
    }

    /// <summary>
    /// Obtiene los datos básicos de la venta: venta, idEmpresa, datosTitular, intervinienteFacturacion e idTipoCliente
    /// </summary>
    private async Task<(Venta Venta, int? IdEmpresa, DatosCliente DatosTitular, Interviniente? IntervinienteFacturacion, long IdTipoCliente)> ObtenerDatosBasicosVentaAsync(
        GenerarCertificadoDesdeVentaRequest request,
        CancellationToken cancellationToken)
    {
        var venta = await _serviciosObtencionDatos.ObtencionDatosVentaServicio.ObtenerVentaAsync(request.IdVentas, cancellationToken);

        var idEmpresaTask = _serviciosObtencionDatos.ObtencionDatosEmpresaServicio.ObtenerIdEmpresaDesdeCompaniaAsync(venta.IdCompania, cancellationToken);

        var datosTitular = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        var intervinienteFacturacion = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion, cancellationToken);

        var idEmpresa = await idEmpresaTask;
        var idTipoCliente = ValoresAdicionales.CalcularIdTipoCliente(venta);

        return (venta, idEmpresa, datosTitular, intervinienteFacturacion, idTipoCliente);
    }

    /// <summary>
    /// Obtiene los datos del documento certificado y del método de pago
    /// </summary>
    private async Task<(long IdTipoPago, string? TipoCuenta, string? NumeroCuenta, string? NumeroPoliza, string? NumeroCertificado, Guid? IdGeneradoPorUsuario)> ObtenerDatosDocumentoYPagoAsync(
        Guid idVentas,
        Venta venta,
        CancellationToken cancellationToken)
    {
        var documentos = await _repositorios.DocumentoRepositorio.ObtenerPorIdVentasAsync(idVentas, cancellationToken);
        var documentoCertificado = documentos.FirstOrDefault(d => 
            d.IdCatTipoDocumento == ValoresConstantes.IdCatTipoDocumentoCertificado && d.Activo);
        
        var metodosPago = await _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ObtenerMetodosPagoAsync(venta, cancellationToken);
        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);
        var (idTipoPago, tipoCuenta, numeroCuenta, _) = await _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ExtraerDatosMetodoPagoAsync(metodoPagoActivo, cancellationToken);

        var tipoCuentaDescripcion = await _serviciosObtencionDatos.ObtencionMetodosPagoServicio
            .ResolverDescripcionTipoCuentaAsync(tipoCuenta, cancellationToken);
        
        var numeroPoliza = documentoCertificado?.IdContratoAffinity.HasValue == true
            ? documentoCertificado.IdContratoAffinity.Value.ToString()
            : null;
        
        return (idTipoPago, tipoCuentaDescripcion, numeroCuenta, numeroPoliza, documentoCertificado?.NumeroCertificado, documentoCertificado?.IdGeneradoPorUsuario);
    }

    /// <summary>
    /// Obtiene la información del plan: tipo (bienes/persona), nombre, propiedades de cobertura y HTML de coberturas
    /// </summary>
    private async Task<(bool EsPersona, string? NombrePlan, bool? IsContentCovered, bool? IsStructureCovered, string? HtmlCoberturas)> ObtenerInformacionPlanAsync(
        Venta venta,
        int? idEmpresa,
        CancellationToken cancellationToken)
    {
        if (!idEmpresa.HasValue)
        {
            throw new InvalidOperationException($"No se puede determinar el tipo de plan: idEmpresa es requerido para la venta {venta.IdVentas}");
        }
        
        var (esPersona, nombrePlan) = await _serviciosObtencionDatos.ObtencionDatosPlanServicio.ObtenerTipoPlanYNombreDesdeCatalogoAsync(
            (long)idEmpresa.Value, 
            venta.IdGrupoProducto, 
            venta.IdPlan,
            venta.IdVentas,
            cancellationToken);
        
        bool? isContentCovered = null;
        bool? isStructureCovered = null;
        string? htmlCoberturas = null;
        
        try
        {
            var planDetalle = await _dependenciasAdicionales.ServicioCatalogos.ObtenerPlanPorIdAsync(
                (long)venta.IdPlan, 
                (long)idEmpresa.Value, 
                cancellationToken);
            
            if (planDetalle != null)
            {
                isContentCovered = planDetalle.IsContentCovered;
                isStructureCovered = planDetalle.IsStructureCovered;
                htmlCoberturas = CoberturasHtmlHelper.ObtenerHtmlCoberturasDesde(planDetalle);
            }
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener propiedades de cobertura del plan",
                ex);
        }
        
        return (esPersona, nombrePlan, isContentCovered, isStructureCovered, htmlCoberturas);
    }

    /// <summary>
    /// Obtiene la dirección asegurada del inmueble (CallePrincipal, CalleSecundaria, Sector) desde Ventas.Inmuebles.
    /// Solo aplica para planes de bienes.
    /// </summary>
    private async Task<string?> ObtenerDireccionAseguradaDesdeInmuebleAsync(Guid idVentas, CancellationToken cancellationToken)
    {
        try
        {
            var inmueble = await _dependenciasAdicionales.InmuebleRepositorio.ObtenerPorIdVentasAsync(
                idVentas, cancellationToken);

            if (inmueble == null)
            {
                _loggerEventGrid.Info("Certificado.DireccionAsegurada: sin inmueble", new Dictionary<string, string> { { "IdVentas", idVentas.ToString() } });
                return null;
            }

            var direccionAsegurada = DatosBienesAffinityHelper.ConstruirDireccionDesdeInmueble(inmueble);
            _loggerEventGrid.Info("Certificado.DireccionAsegurada", new Dictionary<string, string> { { "IdVentas", idVentas.ToString() }, { "Valor", direccionAsegurada ?? "(null)" } });
            return direccionAsegurada;
        }
        catch (Exception ex)
        {
            _loggerEventGrid.Error(
                "Error al obtener dirección asegurada desde inmueble",
                ex);
            return null;
        }
    }
}
