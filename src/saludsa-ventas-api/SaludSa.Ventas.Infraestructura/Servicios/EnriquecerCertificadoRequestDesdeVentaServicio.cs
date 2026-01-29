using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;
using SaludSa.Ventas.Core.Certificado.Dominio.Constantes;
using SaludSa.Ventas.Core.Certificado.Dominio.Repositorios;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Repositorios;
using SaludSa.Ventas.Infraestructura.Servicios.Dependencias;

namespace SaludSa.Ventas.Infraestructura.Servicios;

/// <summary>
/// Implementación del servicio para enriquecer un GenerarCertificadoRequest desde los datos de una venta existente.
/// Esta clase actúa como un orquestador delgado que coordina las llamadas a servicios especializados.
/// </summary>
public class EnriquecerCertificadoRequestDesdeVentaServicio : IEnriquecerCertificadoRequestDesdeVentaServicio
{
    private readonly DependenciasRepositoriosVenta _repositorios;
    private readonly DependenciasServiciosObtencionDatos _serviciosObtencionDatos;
    private readonly IRegistroAffinityServicio _registroAffinityServicio;
    private readonly IConstruccionRequestServicio _construccionRequestServicio;

    public EnriquecerCertificadoRequestDesdeVentaServicio(
        DependenciasRepositoriosVenta repositorios,
        DependenciasServiciosObtencionDatos serviciosObtencionDatos,
        IRegistroAffinityServicio registroAffinityServicio,
        IConstruccionRequestServicio construccionRequestServicio)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _serviciosObtencionDatos = serviciosObtencionDatos ?? throw new ArgumentNullException(nameof(serviciosObtencionDatos));
        _registroAffinityServicio = registroAffinityServicio ?? throw new ArgumentNullException(nameof(registroAffinityServicio));
        _construccionRequestServicio = construccionRequestServicio ?? throw new ArgumentNullException(nameof(construccionRequestServicio));
    }

    public async Task<GenerarCertificadoRequest> EnriquecerDesdeVentaAsync(
        GenerarCertificadoDesdeVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Obtener la venta usando el servicio refactorizado
        var venta = await _serviciosObtencionDatos.ObtencionDatosVentaServicio.ObtenerVentaAsync(request.IdVentas, cancellationToken);

        // 2. Obtener idEmpresa (IdAffinity) desde CompaniaNegocio usando gRPC
        var idEmpresa = await _serviciosObtencionDatos.ObtencionDatosEmpresaServicio.ObtenerIdEmpresaDesdeCompaniaAsync(venta.IdCompania, cancellationToken);

        // 3. Calcular idTipoCliente
        var idTipoCliente = CalcularIdTipoCliente(venta);

        // 4. Obtener datos del cliente titular usando el servicio refactorizado
        var datosTitular = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        
        // 5. Obtener datos del interviniente de facturación
        var intervinienteFacturacion = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion, cancellationToken);

        // 6. Obtener documentos (buscar certificado)
        var documentos = await _repositorios.DocumentoRepositorio.ObtenerPorIdVentasAsync(request.IdVentas, cancellationToken);
        var documentoCertificado = documentos.FirstOrDefault(d => 
            d.IdCatTipoDocumento == ValoresConstantes.IdCatTipoDocumentoCertificado && d.Activo);

        // 7. Obtener métodos de pago usando el servicio refactorizado
        var metodosPago = await _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ObtenerMetodosPagoAsync(venta, cancellationToken);
        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);

        // 8. Extraer datos del método de pago usando el servicio refactorizado
        var (idTipoPago, tipoCuenta, numeroCuenta, _) = _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ExtraerDatosMetodoPago(metodoPagoActivo);

        // 9. Construir NumeroPoliza desde IdContratoAffinity (contract_id de Affinity)
        var numeroPoliza = documentoCertificado?.IdContratoAffinity.HasValue == true
            ? documentoCertificado.IdContratoAffinity.Value.ToString()
            : null;

        // 10. Obtener nombre del plan usando el servicio refactorizado
        var nombrePlan = await _serviciosObtencionDatos.ObtencionDatosPlanServicio.ObtenerNombrePlanAsync(venta.IdPlan, idEmpresa, cancellationToken);

        // 11. Construir el request enriquecido usando el servicio refactorizado
        var datosRequest = new DatosRequestEnriquecidoDesdeVenta(
            Request: request,
            Venta: venta,
            IdEmpresa: idEmpresa,
            IdTipoCliente: idTipoCliente,
            DatosTitular: datosTitular,
            IntervinienteFacturacion: intervinienteFacturacion,
            IdTipoPago: idTipoPago,
            TipoCuenta: tipoCuenta,
            NumeroCuenta: numeroCuenta,
            NombrePlan: nombrePlan,
            NumeroPoliza: numeroPoliza,
            NumeroCertificado: documentoCertificado?.NumeroCertificado,
            IdGeneradoPorUsuario: documentoCertificado?.IdGeneradoPorUsuario);
        
        return _construccionRequestServicio.ConstruirRequestDesdeVenta(datosRequest);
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
        // 1. Obtener la venta usando el servicio refactorizado
        var venta = await _serviciosObtencionDatos.ObtencionDatosVentaServicio.ObtenerVentaAsync(request.IdVentas, cancellationToken);

        int idEmpresa = 9;

        (bool esPersona, string? nombrePlanDesdeCatalogo) = await _serviciosObtencionDatos.ObtencionDatosPlanServicio.ObtenerTipoPlanYNombreDesdeCatalogoAsync(
            (long)idEmpresa, 
            venta.IdGrupoProducto, 
            venta.IdPlan,
            venta.IdVentas,
            cancellationToken);

        // 4-9. Obtener todos los datos necesarios para el registro
        var datosRegistro = await ObtenerDatosParaRegistroAsync(venta, cancellationToken);

        // 10. Registrar en Affinity (persona o bienes) para obtener número de certificado y id de contrato
        (string? numeroCertificado, long? idContratoAffinity) = await _registroAffinityServicio.RegistrarEnAffinitySegunTipoAsync(
            esPersona, venta, datosRegistro, cancellationToken);

        // 11. Obtener nombre del plan (usar el del catálogo o fallback)
        var nombrePlan = nombrePlanDesdeCatalogo ?? await _serviciosObtencionDatos.ObtencionDatosPlanServicio.ObtenerNombrePlanAsync(venta.IdPlan, (int?)idEmpresa, cancellationToken);

        // 12. Construir el request enriquecido usando el servicio refactorizado
        var datosRequestConRegistro = new DatosRequestEnriquecidoConRegistro(
            Request: request,
            Venta: venta,
            IdEmpresa: idEmpresa,
            DatosRegistro: datosRegistro,
            NumeroCertificado: numeroCertificado,
            IdContratoAffinity: idContratoAffinity,
            PlanNombre: nombrePlan,
            IdUsuario: idUsuario);
        
        return _construccionRequestServicio.ConstruirRequestConRegistro(datosRequestConRegistro);
    }

    /// <summary>
    /// Obtiene todos los datos necesarios para el registro en Affinity
    /// </summary>
    private async Task<DatosRegistroAffinity> ObtenerDatosParaRegistroAsync(Venta venta, CancellationToken cancellationToken)
    {
        var datosTitular = await _serviciosObtencionDatos.ObtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        var intervinienteFacturacion = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion, cancellationToken);
        var metodosPago = await _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ObtenerMetodosPagoAsync(venta, cancellationToken);
        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);
        var (idTipoPago, tipoCuenta, numeroCuenta, _) = _serviciosObtencionDatos.ObtencionMetodosPagoServicio.ExtraerDatosMetodoPago(metodoPagoActivo);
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
    /// Calcula el idTipoCliente comparando los IDs de cliente contratante y titular
    /// </summary>
    private static long CalcularIdTipoCliente(Venta venta)
    {
        // Si IdClienteTipoContratante == IdClienteTipoTitular → idTipoCliente = 1
        // Si IdClienteTipoContratante != IdClienteTipoTitular → idTipoCliente = 2
        return venta.IdClienteTipoContratante == venta.IdClienteTipoTitular ? 1 : 2;
    }
}
