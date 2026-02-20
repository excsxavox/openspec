using SaludSa.Compartido.Logging.Abstractions;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Helpers;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Core.Shared.Aplicacion.UnidadTrabajo;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using System.Data.Common;
using System.Data;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.CasosDeUso;

/// <summary>
/// Caso de uso para enriquecer un GenerarCertificadoRequest desde los datos de una venta existente.
/// Este caso de uso orquesta las llamadas a servicios especializados para obtener y preparar los datos necesarios.
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaCasoDeUso : IEnriquecerCertificadoRequestDesdeVentaServicio
{
    private readonly IDependenciasRepositoriosCertificado _repositorios;
    private readonly IDependenciasServiciosObtencionDatos _serviciosObtencionDatos;
    private readonly IRegistroAffinityServicio _registroAffinityServicio;
    private readonly IConstruccionRequestServicio _construccionRequestServicio;
    private readonly ILoggerPort _loggerEventGrid;
    private readonly IDependenciasAdicionalesEnriquecerCertificado _dependenciasAdicionales;
    private readonly IObtenerDatosAdicionalesFactory _obtenerDatosAdicionalesFactory;

    public EnriquecerCertificadoRequestDesdeVentaCasoDeUso(
        IDependenciasRepositoriosCertificado repositorios,
        IDependenciasServiciosObtencionDatos serviciosObtencionDatos,
        IRegistroAffinityServicio registroAffinityServicio,
        IConstruccionRequestServicio construccionRequestServicio,
        ILoggerPort loggerEventGrid,
        IDependenciasAdicionalesEnriquecerCertificado dependenciasAdicionales,
        IObtenerDatosAdicionalesFactory obtenerDatosAdicionalesFactory)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _serviciosObtencionDatos = serviciosObtencionDatos ?? throw new ArgumentNullException(nameof(serviciosObtencionDatos));
        _registroAffinityServicio = registroAffinityServicio ?? throw new ArgumentNullException(nameof(registroAffinityServicio));
        _construccionRequestServicio = construccionRequestServicio ?? throw new ArgumentNullException(nameof(construccionRequestServicio));
        _loggerEventGrid = loggerEventGrid ?? throw new ArgumentNullException(nameof(loggerEventGrid));
        _dependenciasAdicionales = dependenciasAdicionales ?? throw new ArgumentNullException(nameof(dependenciasAdicionales));
        _obtenerDatosAdicionalesFactory = obtenerDatosAdicionalesFactory ?? throw new ArgumentNullException(nameof(obtenerDatosAdicionalesFactory));
    }

    public async Task<GenerarCertificadoRequest> EnriquecerDesdeVentaAsync(
        GenerarCertificadoDesdeVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        // Fase 1: obtener datos básicos de la venta (internamente paraleliza titular + interviniente)
        var datosBasicos = await ObtenerDatosBasicosVentaAsync(request, cancellationToken);
        
        // Fase 2: documento/pago e información del plan son independientes entre sí
        var datosDocumentoYPagoTask = ObtenerDatosDocumentoYPagoAsync(request.IdVentas, datosBasicos.Venta, cancellationToken);
        var informacionPlanTask = ObtenerInformacionPlanAsync(datosBasicos.Venta, datosBasicos.IdEmpresa, cancellationToken);

        await Task.WhenAll(datosDocumentoYPagoTask, informacionPlanTask);

        var datosDocumentoYPago = await datosDocumentoYPagoTask;
        var informacionPlan = await informacionPlanTask;
        
        // Fase 3: datos adicionales (dependen del tipo de plan)
        var casoDeUsoAdicionales = _obtenerDatosAdicionalesFactory.ObtenerCasoDeUso(
            informacionPlan.EsPersona,
            datosBasicos.IdTipoCliente);
        
        var datosAdicionales = await casoDeUsoAdicionales.ObtenerDatosAdicionalesAsync(
            datosBasicos.Venta,
            datosBasicos.DatosTitular,
            cancellationToken);
        
        // 5. Construir el request enriquecido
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
            SolicitanteEmail: datosAdicionales.SolicitanteEmail);
        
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

        // idEmpresa usa gRPC (no DbContext), se puede ejecutar en paralelo con las consultas DB secuenciales
        var idEmpresaTask = _serviciosObtencionDatos.ObtencionDatosEmpresaServicio.ObtenerIdEmpresaDesdeCompaniaAsync(venta.IdCompania, cancellationToken);

        // Estas consultas comparten DbContext scoped, deben ser secuenciales
        var datosTitular = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        var intervinienteFacturacion = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion, cancellationToken);

        var idEmpresa = await idEmpresaTask;
        var idTipoCliente = CalcularIdTipoCliente(venta);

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
        // Ambos usan DbContext scoped, deben ser secuenciales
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
    /// Obtiene la información del plan: tipo (bienes/persona), nombre, propiedades de cobertura y HTML de coberturas.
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
    /// Calcula el idTipoCliente comparando los IDs de cliente contratante y titular.
    /// </summary>
    private static long CalcularIdTipoCliente(Venta venta)
    {
        return venta.IdClienteTipoContratante == venta.IdClienteTipoTitular
            ? ValoresAdicionales.IdTipoClienteMismoContratanteTitular
            : ValoresAdicionales.IdTipoClienteContratanteTitularDiferentes;
    }
}
