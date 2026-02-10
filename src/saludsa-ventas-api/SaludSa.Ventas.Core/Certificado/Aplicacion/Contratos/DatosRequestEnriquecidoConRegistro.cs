using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;

/// <summary>
/// Datos para construir request enriquecido con registro
/// </summary>
public sealed record DatosRequestEnriquecidoConRegistro(
    GenerarCertificadoDesdeVentaRequest Request,
    Venta Venta,
    int IdEmpresa,
    DatosRegistroAffinity DatosRegistro,
    string? NumeroCertificado,
    long? IdContratoAffinity,
    string? PlanNombre,
    Guid? IdUsuario);
