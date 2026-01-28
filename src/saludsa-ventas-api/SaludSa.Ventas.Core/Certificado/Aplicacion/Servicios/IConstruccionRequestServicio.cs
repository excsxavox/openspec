using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Servicios;

/// <summary>
/// Servicio para construir el request enriquecido
/// </summary>
public interface IConstruccionRequestServicio
{
    /// <summary>
    /// Construye el request enriquecido desde venta
    /// </summary>
    GenerarCertificadoRequest ConstruirRequestDesdeVenta(
        GenerarCertificadoDesdeVentaRequest request,
        Venta venta,
        int? idEmpresa,
        long idTipoCliente,
        DatosCliente datosTitular,
        Interviniente? intervinienteFacturacion,
        long idTipoPago,
        string? tipoCuenta,
        string? numeroCuenta,
        string? nombrePlan,
        string? numeroPoliza,
        string? numeroCertificado,
        Guid? idGeneradoPorUsuario);

    /// <summary>
    /// Construye el request enriquecido con registro en Affinity
    /// </summary>
    GenerarCertificadoRequest ConstruirRequestConRegistro(
        GenerarCertificadoDesdeVentaRequest request,
        Venta venta,
        int idEmpresa,
        DatosRegistroAffinity datosRegistro,
        string? numeroCertificado,
        long? idContratoAffinity,
        string? nombrePlan,
        Guid? idUsuario);

    /// <summary>
    /// Construye el request para registrar persona en Affinity
    /// </summary>
    object ConstruirRequestRegistrarPersona(DatosRequestRegistrarPersona datos);

    /// <summary>
    /// Construye el request para registrar propiedad en Affinity
    /// </summary>
    object ConstruirRequestRegistrarPropiedad(DatosRequestRegistrarPropiedad datos);
}
