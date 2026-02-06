using SaludSa.Ventas.Core.Certificado.Entidades;
using SaludSa.Ventas.Core.Cliente.Dominio.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Datos para construir request enriquecido desde venta
/// </summary>
public sealed record DatosRequestEnriquecidoDesdeVenta(
    GenerarCertificadoDesdeVentaRequest Request,
    Venta Venta,
    int? IdEmpresa,
    long IdTipoCliente,
    DatosCliente DatosTitular,
    Interviniente? IntervinienteFacturacion,
    long IdTipoPago,
    string? TipoCuenta,
    string? NumeroCuenta,
    string? NombrePlan,
    string? NumeroPoliza,
    string? NumeroCertificado,
    Guid? IdGeneradoPorUsuario);
