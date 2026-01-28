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
    
    // Servicios refactorizados usando interfaces
    private readonly IObtencionDatosVentaServicio _obtencionDatosVentaServicio;
    private readonly IObtencionDatosEmpresaServicio _obtencionDatosEmpresaServicio;
    private readonly IObtencionDatosClienteServicio _obtencionDatosClienteServicio;
    private readonly IObtencionMetodosPagoServicio _obtencionMetodosPagoServicio;
    private readonly IObtencionDatosPlanServicio _obtencionDatosPlanServicio;
    private readonly IRegistroAffinityServicio _registroAffinityServicio;
    private readonly IConstruccionRequestServicio _construccionRequestServicio;

    public EnriquecerCertificadoRequestDesdeVentaServicio(
        DependenciasRepositoriosVenta repositorios,
        IObtencionDatosVentaServicio obtencionDatosVentaServicio,
        IObtencionDatosEmpresaServicio obtencionDatosEmpresaServicio,
        IObtencionDatosClienteServicio obtencionDatosClienteServicio,
        IObtencionMetodosPagoServicio obtencionMetodosPagoServicio,
        IObtencionDatosPlanServicio obtencionDatosPlanServicio,
        IRegistroAffinityServicio registroAffinityServicio,
        IConstruccionRequestServicio construccionRequestServicio)
    {
        _repositorios = repositorios ?? throw new ArgumentNullException(nameof(repositorios));
        _obtencionDatosVentaServicio = obtencionDatosVentaServicio ?? throw new ArgumentNullException(nameof(obtencionDatosVentaServicio));
        _obtencionDatosEmpresaServicio = obtencionDatosEmpresaServicio ?? throw new ArgumentNullException(nameof(obtencionDatosEmpresaServicio));
        _obtencionDatosClienteServicio = obtencionDatosClienteServicio ?? throw new ArgumentNullException(nameof(obtencionDatosClienteServicio));
        _obtencionMetodosPagoServicio = obtencionMetodosPagoServicio ?? throw new ArgumentNullException(nameof(obtencionMetodosPagoServicio));
        _obtencionDatosPlanServicio = obtencionDatosPlanServicio ?? throw new ArgumentNullException(nameof(obtencionDatosPlanServicio));
        _registroAffinityServicio = registroAffinityServicio ?? throw new ArgumentNullException(nameof(registroAffinityServicio));
        _construccionRequestServicio = construccionRequestServicio ?? throw new ArgumentNullException(nameof(construccionRequestServicio));
    }

    public async Task<GenerarCertificadoRequest> EnriquecerDesdeVentaAsync(
        GenerarCertificadoDesdeVentaRequest request,
        CancellationToken cancellationToken = default)
    {
        // 1. Obtener la venta usando el servicio refactorizado
        var venta = await _obtencionDatosVentaServicio.ObtenerVentaAsync(request.IdVentas, cancellationToken);

        // 2. Obtener idEmpresa (IdAffinity) desde CompaniaNegocio usando gRPC
        var idEmpresa = await _obtencionDatosEmpresaServicio.ObtenerIdEmpresaDesdeCompaniaAsync(venta.IdCompania, cancellationToken);

        // 3. Calcular idTipoCliente
        var idTipoCliente = CalcularIdTipoCliente(venta);

        // 4. Obtener datos del cliente titular usando el servicio refactorizado
        var datosTitular = await _obtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        
        // 5. Obtener datos del interviniente de facturación
        var intervinienteFacturacion = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion, cancellationToken);

        // 6. Obtener documentos (buscar certificado)
        var documentos = await _repositorios.DocumentoRepositorio.ObtenerPorIdVentasAsync(request.IdVentas, cancellationToken);
        var documentoCertificado = documentos.FirstOrDefault(d => 
            d.IdCatTipoDocumento == ValoresConstantes.IdCatTipoDocumentoCertificado && d.Activo);

        // 7. Obtener métodos de pago usando el servicio refactorizado
        var metodosPago = await _obtencionMetodosPagoServicio.ObtenerMetodosPagoAsync(venta, cancellationToken);
        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);

        // 8. Extraer datos del método de pago usando el servicio refactorizado
        var (idTipoPago, tipoCuenta, numeroCuenta, _) = _obtencionMetodosPagoServicio.ExtraerDatosMetodoPago(metodoPagoActivo);

        // 9. Construir NumeroPoliza desde IdContratoAffinity (contract_id de Affinity)
        var numeroPoliza = documentoCertificado?.IdContratoAffinity.HasValue == true
            ? documentoCertificado.IdContratoAffinity.Value.ToString()
            : null;

        // 10. Obtener nombre del plan usando el servicio refactorizado
        var nombrePlan = await _obtencionDatosPlanServicio.ObtenerNombrePlanAsync(venta.IdPlan, idEmpresa, cancellationToken);

        // 11. Construir el request enriquecido usando el servicio refactorizado
        return _construccionRequestServicio.ConstruirRequestDesdeVenta(
            request,
            venta,
            idEmpresa,
            idTipoCliente,
            datosTitular,
            intervinienteFacturacion,
            idTipoPago,
            tipoCuenta,
            numeroCuenta,
            nombrePlan,
            numeroPoliza,
            documentoCertificado?.NumeroCertificado,
            documentoCertificado?.IdGeneradoPorUsuario);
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
        var venta = await _obtencionDatosVentaServicio.ObtenerVentaAsync(request.IdVentas, cancellationToken);

        int idEmpresa = 9;

        (bool esPersona, string? nombrePlanDesdeCatalogo) = await _obtencionDatosPlanServicio.ObtenerTipoPlanYNombreDesdeCatalogoAsync(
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
        var nombrePlan = nombrePlanDesdeCatalogo ?? await _obtencionDatosPlanServicio.ObtenerNombrePlanAsync(venta.IdPlan, (int?)idEmpresa, cancellationToken);

        // 12. Construir el request enriquecido usando el servicio refactorizado
        return _construccionRequestServicio.ConstruirRequestConRegistro(
            request,
            venta,
            idEmpresa,
            datosRegistro,
            numeroCertificado,
            idContratoAffinity,
            nombrePlan,
            idUsuario);
    }

    /// <summary>
    /// Obtiene todos los datos necesarios para el registro en Affinity
    /// </summary>
    private async Task<DatosRegistroAffinity> ObtenerDatosParaRegistroAsync(Venta venta, CancellationToken cancellationToken)
    {
        var datosTitular = await _obtencionDatosClienteServicio.ObtenerDatosClienteAsync(venta.IdClienteTipoTitular, cancellationToken);
        var intervinienteFacturacion = await _repositorios.IntervinienteRepositorio.ObtenerPorIdAsync(
            venta.IdIntervinienteTipoFacturacion, cancellationToken);
        var metodosPago = await _obtencionMetodosPagoServicio.ObtenerMetodosPagoAsync(venta, cancellationToken);
        var metodoPagoActivo = metodosPago.FirstOrDefault(mp => mp.Activo);
        var (idTipoPago, tipoCuenta, numeroCuenta, _) = _obtencionMetodosPagoServicio.ExtraerDatosMetodoPago(metodoPagoActivo);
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
