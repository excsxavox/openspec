using SaludSa.Ventas.Core.Certificado.Aplicacion.Contratos;
using SaludSa.Ventas.Core.Certificado.Entidades;

namespace SaludSa.Ventas.Infraestructura.Servicios.Datos;

/// <summary>
/// Datos para construir request enriquecido con registro
/// </summary>
internal sealed record DatosRequestEnriquecidoConRegistro(
    GenerarCertificadoDesdeVentaRequest Request,
    Venta Venta,
    int IdEmpresa,
    DatosRegistroAffinity DatosRegistro,
    string? NumeroCertificado,
    long? IdContratoAffinity,
    string? PlanNombre,
    Guid? IdUsuario);
